# Plano de Ação — Fix ComandaMonitoramentoService

## Diagnóstico

### Sintoma observado

O arquivo `error-20260512.txt` mostra o seguinte padrão:

```
[23:43:58 ERR] SqlException Error 64 — O nome da rede especificado não está mais disponível
[23:43:58 ERR] Named Pipes Provider, error: 40 — Could not open connection to SQL Server
[23:43:58 ERR] (x6 simultâneos — mesmo timestamp)
[23:44:58 ERR] (x6 simultâneos)
[23:45:58 ERR] (x6 simultâneos)
... loop infinito a cada ~60 segundos
```

### Causa raiz

O SQL Server ficou inacessível via rede durante operação normal (SqlException error 64: "O nome da rede especificado não está mais disponível"). Isso é diferente de `DatabaseNotConfiguredException` — o banco **está configurado**, mas o servidor saiu da rede.

`ComandaMonitoramentoService` tem um guard para `DatabaseNotConfiguredException` (linha 200-201), mas **não tem nenhum tratamento** para falhas de conectividade de rede, que continuam gerando `LogError` a cada ciclo do timer.

### Por que são 6 erros simultâneos

`ExecutarVerificacaoAsync()` dispara 5 tasks em paralelo via `Task.WhenAll()` + 1 chamada sequencial depois:

| # | Método | Linha |
|---|---|---|
| 1 | `VerificarComandasAbertasMuitoTempoAsync()` | 248 |
| 2 | `VerificarMesasSemPedidoAsync()` | 311 |
| 3 | `VerificarComandasValorAltoAsync()` | 379 |
| 4 | `VerificarQrCodesExpirandoAsync()` | 440 |
| 5 | `VerificarAltaOcupacaoAsync()` | 551 |
| 6 | `CalcularEstatisticasAsync()` | 660 |

Cada método abre sua própria conexão com `CreateConnectionAsync()`. Quando o SQL Server está fora, todos os 6 falham e cada um chama `LogError()` independentemente. O catch externo em `ExecutarVerificacaoAsync()` (linha 232) também logaria, mas como os métodos têm catch interno, o erro é absorvido por cada um — resultando em exatamente 6 ERR por ciclo.

### Impacto

- Logs de erro crescem indefinidamente enquanto o servidor estiver fora
- Retenção é 2 dias — sem risco de disco cheio em produção normal
- Mas em ambientes com servidor instável, os logs ficam poluídos com centenas de erros
- Dificulta diagnóstico de erros reais porque o sinal fica enterrado no ruído

---

## Plano de Ação

### Abordagem escolhida: Circuit Breaker + Downgrade para WARN

A abordagem mais segura e preserva a funcionalidade do serviço:

1. **Contador de falhas consecutivas** — incrementa a cada ciclo que falha por motivo de rede/SQL
2. **Threshold** — após N falhas consecutivas (proposta: 3), parar de logar ERR e mudar para WARN
3. **Reset automático** — quando um ciclo bem-sucedido ocorre, zera o contador
4. **Log único de transição** — um único ERR ao entrar no estado "degradado" e um INFO ao sair

Alternativas consideradas e descartadas:

| Alternativa | Motivo para não usar |
|---|---|
| Desligar o serviço após N falhas | Perde alertas quando o servidor voltar; exige restart manual |
| Pré-check de conectividade antes do `Task.WhenAll` | Adiciona uma 7ª conexão de "ping"; não elimina race condition entre check e execução |
| Remover o serviço inteiro | Funcionalidade ainda é usada; alertas de comandas abertas têm valor operacional |

### Mudanças planejadas

**Arquivo:** `src/Core/Services/ComandaMonitoramentoService.cs`

#### 1. Adicionar campos de estado do circuit breaker

```csharp
private int _falhasConectividadeConsecutivas = 0;
private const int MaxFalhasAntesDegradar = 3;
private bool _emEstadoDegradado = false;
```

#### 2. Criar método auxiliar `IsNetworkSqlException(Exception)`

```csharp
private static bool IsNetworkSqlException(Exception ex)
{
    if (ex is SqlException sqlEx)
        return sqlEx.Number == 64 || sqlEx.Number == -2 || sqlEx.Number == 2;
    return ex.InnerException is SqlException inner && IsNetworkSqlException(inner);
}
```

SqlException numbers relevantes:
- **64** — "The specified network name is no longer available"
- **-2** — timeout de conexão
- **2** — "A network-related or instance-specific error"

#### 3. Modificar cada catch nos 6 métodos

Trocar o padrão atual:
```csharp
catch (Exception ex)
{
    LogError("Erro ao verificar ...", ex);
}
```

Por:
```csharp
catch (Exception ex)
{
    if (!IsNetworkSqlException(ex))
        LogError("Erro ao verificar ...", ex);
    // erros de rede são tratados centralmente em ExecutarVerificacaoAsync
    throw; // propagar para o WhenAll capturar
}
```

#### 4. Modificar `ExecutarVerificacaoAsync` para tratar falhas de rede centralmente

```csharp
catch (Exception ex) when (IsNetworkSqlException(ex))
{
    _falhasConectividadeConsecutivas++;
    if (!_emEstadoDegradado && _falhasConectividadeConsecutivas >= MaxFalhasAntesDegradar)
    {
        _emEstadoDegradado = true;
        LogError($"SQL Server inacessível após {_falhasConectividadeConsecutivas} tentativas — monitoramento em modo degradado (logs de rede suprimidos até reconexão)");
    }
    else if (!_emEstadoDegradado)
    {
        LogWarning($"Falha de conectividade com SQL Server (tentativa {_falhasConectividadeConsecutivas}/{MaxFalhasAntesDegradar})", ex);
    }
    // em estado degradado: silêncio total — sem log por ciclo
}
catch (Exception ex)
{
    LogError("Erro inesperado na verificação de monitoramento", ex);
}
```

E no bloco de sucesso, resetar o circuit breaker:
```csharp
if (_emEstadoDegradado)
{
    LogInfo("Conexão com SQL Server restaurada — monitoramento voltando ao normal");
    _emEstadoDegradado = false;
}
_falhasConectividadeConsecutivas = 0;
```

#### 5. Ajustar `CalcularEstatisticasAsync`

Esse método roda **fora** do `Task.WhenAll`, após ele. Se o WhenAll já falhou por rede, `CalcularEstatisticasAsync` não deve rodar. A solução é verificar o estado antes de chamar:

```csharp
// Só calcular estatísticas se a verificação passou sem erro de rede
if (!_emEstadoDegradado || _falhasConectividadeConsecutivas < MaxFalhasAntesDegradar)
{
    var estatisticas = await CalcularEstatisticasAsync();
    VerificacaoConcluida?.Invoke(this, estatisticas);
}
```

---

## Resultado esperado após o fix

| Situação | Comportamento atual | Comportamento após fix |
|---|---|---|
| SQL Server fora — 1ª falha | 6 ERR imediatos | 6 WARN (1 por método) → 1 WARN consolidado |
| SQL Server fora — 2ª falha | 6 ERR | 1 WARN consolidado |
| SQL Server fora — 3ª+ falha | 6 ERR por ciclo, indefinidamente | 1 ERR de transição, depois **silêncio total** |
| SQL Server volta | 6 ERR no próximo ciclo | 1 INFO "conexão restaurada", operação normal |

---

## Ordem de implementação

1. Adicionar campos `_falhasConectividadeConsecutivas`, `_emEstadoDegradado`, `MaxFalhasAntesDegradar`
2. Implementar `IsNetworkSqlException()`
3. Modificar cada um dos 6 métodos para propagar exceção de rede (em vez de absorver)
4. Modificar `ExecutarVerificacaoAsync()` — bloco de sucesso + catch de rede + catch geral
5. Ajustar chamada de `CalcularEstatisticasAsync()` com guard de estado
6. Testar com SQL Server acessível (comportamento normal inalterado)
7. Testar simulando queda de rede (desligar SQL Server)

---

## Arquivos afetados

- `src/Core/Services/ComandaMonitoramentoService.cs` — único arquivo alterado

## Branch

`fix/remover-monitoramento-problematico`

## Versão alvo

3.5.6 (não incrementar antes de validar o fix)
