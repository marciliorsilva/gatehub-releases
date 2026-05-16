import argparse
import socket
import time
from dataclasses import dataclass
from typing import Dict, Optional, Tuple


DEFAULT_IP = "192.168.25.180"
DEFAULT_UDP_PORT = 2000
DEFAULT_TCP1_PORT = 2000
DEFAULT_TCP2_PORT = 2001


class PlacaErro(Exception):
    """Erro base para operacoes com a placa."""


@dataclass
class RespostaUDP:
    endereco: Tuple[str, int]
    dados: bytes

    @property
    def hex(self) -> str:
        return " ".join(f"{byte:02X}" for byte in self.dados)


@dataclass
class StatusPlaca:
    funcao: int
    bytes_status: Dict[str, int]
    tcp1_ativo: bool = False
    tcp2_ativo: bool = False
    rele1_ativo: bool = False
    rele2_ativo: bool = False
    led2_ativo: bool = False
    led3_ativo: bool = False
    ser1_ativo: Optional[bool] = None
    ser2_ativo: Optional[bool] = None
    rb0_ativo: Optional[bool] = None
    rb1_ativo: Optional[bool] = None
    rb2_ativo: Optional[bool] = None
    rb3_ativo: Optional[bool] = None
    rg6_ativo: Optional[bool] = None
    h2_ativo: Optional[bool] = None
    h3_ativo: Optional[bool] = None
    e0_ativo: Optional[bool] = None
    e1_ativo: Optional[bool] = None
    g4_ativo: Optional[bool] = None
    g5_ativo: Optional[bool] = None
    tempo_rele1: Optional[int] = None
    tempo_rele2: Optional[int] = None


class PlacaSECClient:
    """
    Cliente simples para testar comunicacao TCP e UDP com a placa SEC.

    Este modulo foi montado a partir do comportamento observado no projeto
    WinForms e serve como utilitario de bancada.
    """

    def __init__(
        self,
        ip: str = DEFAULT_IP,
        udp_port: int = DEFAULT_UDP_PORT,
        tcp1_port: int = DEFAULT_TCP1_PORT,
        tcp2_port: int = DEFAULT_TCP2_PORT,
        timeout: float = 3.0,
    ) -> None:
        self.ip = ip
        self.udp_port = udp_port
        self.tcp1_port = tcp1_port
        self.tcp2_port = tcp2_port
        self.timeout = timeout

        self.udp_socket: Optional[socket.socket] = None
        self.tcp1_socket: Optional[socket.socket] = None
        self.tcp2_socket: Optional[socket.socket] = None

    # -----------------------------
    # Utilitarios
    # -----------------------------
    def _ensure_udp(self) -> socket.socket:
        if self.udp_socket is None:
            sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
            sock.settimeout(self.timeout)
            self.udp_socket = sock
        return self.udp_socket

    def _connect_tcp(self, port: int) -> socket.socket:
        sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        sock.settimeout(self.timeout)
        sock.connect((self.ip, port))
        return sock

    @staticmethod
    def _hex(data: bytes) -> str:
        return " ".join(f"{byte:02X}" for byte in data)

    @staticmethod
    def _build_display_payload(linha1: str, linha2: str) -> bytes:
        linha1 = (linha1 or "")[:16].ljust(16)
        linha2 = (linha2 or "")[:16].ljust(16)
        payload = (linha1 + linha2).encode("ascii", errors="replace")
        return bytes([0x55, 0xAA, 0x05, 0x20]) + payload

    # -----------------------------
    # UDP
    # -----------------------------
    def send_udp(self, payload: bytes) -> int:
        sock = self._ensure_udp()
        return sock.sendto(payload, (self.ip, self.udp_port))

    def recv_udp(self, buffer_size: int = 2048) -> RespostaUDP:
        sock = self._ensure_udp()
        dados, endereco = sock.recvfrom(buffer_size)
        return RespostaUDP(endereco=endereco, dados=dados)

    def send_and_recv_udp(self, payload: bytes, buffer_size: int = 2048) -> RespostaUDP:
        self.send_udp(payload)
        return self.recv_udp(buffer_size=buffer_size)

    def verificar_conexao(self) -> RespostaUDP:
        return self.send_and_recv_udp(bytes([0x55, 0xAA, 0x00, 0x00]))

    def iniciar_monitoramento(self) -> int:
        return self.send_udp(bytes([0x55, 0xAA, 0x02, 0x00]))

    def ler_status(self, tentativas: int = 3, janela_escuta: float = 2.0) -> StatusPlaca:
        """
        Solicita status da placa e tenta encontrar um pacote valido.

        Algumas placas devolvem um ack curto como 55 AA 00 00 antes do
        pacote detalhado. Por isso enviamos o comando de monitoramento e
        ficamos escutando por uma pequena janela, ignorando respostas curtas.
        """
        ultimo_erro: Optional[Exception] = None
        ultimo_hex: Optional[str] = None

        for _ in range(tentativas):
            self.send_udp(bytes([0x55, 0xAA, 0x02, 0x00]))
            limite = time.time() + janela_escuta

            while time.time() < limite:
                try:
                    resposta = self.recv_udp()
                    ultimo_hex = resposta.hex

                    if resposta.dados == bytes([0x55, 0xAA, 0x00, 0x00]):
                        ultimo_erro = PlacaErro("Ack curto recebido; aguardando pacote detalhado.")
                        continue

                    return self.parse_status_udp(resposta.dados)
                except socket.timeout as exc:
                    ultimo_erro = exc
                    continue
                except PlacaErro as exc:
                    ultimo_erro = exc
                    continue

        detalhe = f" Ultimo pacote recebido: {ultimo_hex}" if ultimo_hex else ""
        raise PlacaErro(f"Nao foi possivel obter um pacote de status valido.{detalhe}") from ultimo_erro

    def forcar_desconexao_tcp1(self) -> int:
        return self.send_udp(bytes([0x55, 0xAA, 0x01, 0x01, 0x01]))

    def forcar_desconexao_tcp2(self) -> int:
        return self.send_udp(bytes([0x55, 0xAA, 0x01, 0x01, 0x02]))

    def preparar_display(self) -> int:
        return self.send_udp(bytes([0x55, 0xAA, 0x04, 0x01, 0x01]))

    def enviar_display(self, linha1: str, linha2: str) -> int:
        payload = self._build_display_payload(linha1, linha2)
        return self.send_udp(payload)

    def comando_io(
        self,
        b0: int,
        b1: int,
        b2: int,
        b3: int,
        tempo_rele1: int = 0,
        tempo_rele2: int = 0,
    ) -> int:
        payload = bytes(
            [
                0x55,
                0xAA,
                0x03,
                0x06,
                b0 & 0xFF,
                b1 & 0xFF,
                b2 & 0xFF,
                b3 & 0xFF,
                tempo_rele1 & 0xFF,
                tempo_rele2 & 0xFF,
            ]
        )
        return self.send_udp(payload)

    def _comando_io_zero(self, b0: int = 0, b1: int = 0, b2: int = 0, b3: int = 0, tempo_rele1: int = 0, tempo_rele2: int = 0) -> int:
        return self.comando_io(b0=b0, b1=b1, b2=b2, b3=b3, tempo_rele1=tempo_rele1, tempo_rele2=tempo_rele2)

    # -----------------------------
    # Acoes de bancada inferidas do VB
    # -----------------------------
    def ligar_rele1(self) -> int:
        return self._comando_io_zero(b0=0x02)

    def desligar_rele1(self) -> int:
        return self._comando_io_zero(b0=0x01)

    def ligar_rele2(self) -> int:
        return self._comando_io_zero(b0=0x10)

    def desligar_rele2(self) -> int:
        return self._comando_io_zero(b0=0x08)

    def temporizar_rele1(self, tempo: int) -> int:
        return self._comando_io_zero(b0=0x06, tempo_rele1=tempo)

    def temporizar_rele2(self, tempo: int) -> int:
        return self._comando_io_zero(b0=0x30, tempo_rele2=tempo)

    def ligar_led2(self) -> int:
        return self._comando_io_zero(b0=0x80)

    def desligar_led2(self) -> int:
        return self._comando_io_zero(b0=0x40)

    def ligar_led3(self) -> int:
        return self._comando_io_zero(b1=0x02)

    def desligar_led3(self) -> int:
        return self._comando_io_zero(b1=0x01)

    # -----------------------------
    # Parser de status
    # -----------------------------
    @staticmethod
    def _byte_to_bits(byte_value: int) -> str:
        return format(byte_value & 0xFF, "08b")

    @staticmethod
    def _bit_from_label_style(bits: str, index: int) -> int:
        return int(bits[index])

    def parse_status_udp(self, data: bytes) -> StatusPlaca:
        """
        Interpreta a resposta UDP da placa com base na logica observada no VB.

        Estruturas observadas:
        - Funcao 02: bytes de status iniciam no indice 5
        - Outras funcoes: bytes de status iniciam no indice 4
        """
        if len(data) < 5:
            raise PlacaErro(f"Pacote UDP insuficiente para interpretar status: {self._hex(data)}")

        if data[0] != 0x55 or data[1] != 0xAA:
            raise PlacaErro(f"Cabecalho UDP inesperado: {self._hex(data)}")

        funcao = data[2]
        offset = 5 if funcao == 0x02 else 4

        minimo_necessario = offset + 1
        if len(data) < minimo_necessario:
            raise PlacaErro(f"Pacote UDP sem bytes suficientes para a funcao 0x{funcao:02X}: {self._hex(data)}")

        status_bytes = {}
        for i in range(6):
            idx = offset + i
            status_bytes[f"B{i}"] = data[idx] if idx < len(data) else 0

        b0 = self._byte_to_bits(status_bytes["B0"])
        b1 = self._byte_to_bits(status_bytes["B1"])
        b2 = self._byte_to_bits(status_bytes["B2"])
        b3 = self._byte_to_bits(status_bytes["B3"])
        b4 = self._byte_to_bits(status_bytes["B4"])

        status = StatusPlaca(
            funcao=funcao,
            bytes_status=status_bytes,
        )

        if funcao == 0x00:
            status.tcp1_ativo = self._bit_from_label_style(b0, 7) == 1
            status.tcp2_ativo = self._bit_from_label_style(b0, 6) == 1

        if funcao == 0x02:
            status.ser2_ativo = self._bit_from_label_style(b2, 1) == 0
            status.ser1_ativo = self._bit_from_label_style(b2, 2) == 0
            status.rb0_ativo = self._bit_from_label_style(b2, 3) == 0
            status.rb1_ativo = self._bit_from_label_style(b2, 4) == 0
            status.rb2_ativo = self._bit_from_label_style(b2, 5) == 0
            status.rb3_ativo = self._bit_from_label_style(b2, 6) == 0
            status.rg6_ativo = self._bit_from_label_style(b2, 7) == 0
            status.rele2_ativo = self._bit_from_label_style(b0, 5) == 1
            status.rele1_ativo = self._bit_from_label_style(b0, 7) == 1
            status.tempo_rele1 = int(b3, 2)
            status.tempo_rele2 = int(b4, 2)

        if funcao == 0x03:
            status.led3_ativo = self._bit_from_label_style(b0, 2) == 1
            status.led2_ativo = self._bit_from_label_style(b0, 3) == 1
            status.rele2_ativo = self._bit_from_label_style(b0, 5) == 1
            status.rele1_ativo = self._bit_from_label_style(b0, 7) == 1
            status.h3_ativo = self._bit_from_label_style(b1, 2) == 1
            status.h2_ativo = self._bit_from_label_style(b1, 3) == 1
            status.e1_ativo = self._bit_from_label_style(b1, 4) == 1
            status.e0_ativo = self._bit_from_label_style(b1, 5) == 1
            status.g5_ativo = self._bit_from_label_style(b1, 6) == 1
            status.g4_ativo = self._bit_from_label_style(b1, 7) == 1

        return status

    # -----------------------------
    # TCP
    # -----------------------------
    def conectar_tcp1(self) -> None:
        self.fechar_tcp1()
        self.tcp1_socket = self._connect_tcp(self.tcp1_port)

    def conectar_tcp2(self) -> None:
        self.fechar_tcp2()
        self.tcp2_socket = self._connect_tcp(self.tcp2_port)

    def conectar_todos_tcp(self) -> None:
        self.conectar_tcp1()
        self.conectar_tcp2()

    def enviar_tcp1(self, texto: str) -> int:
        if self.tcp1_socket is None:
            raise PlacaErro("TCP1 nao conectado.")
        dados = texto.encode("ascii", errors="replace")
        return self.tcp1_socket.send(dados)

    def enviar_tcp2(self, texto: str) -> int:
        if self.tcp2_socket is None:
            raise PlacaErro("TCP2 nao conectado.")
        dados = texto.encode("ascii", errors="replace")
        return self.tcp2_socket.send(dados)

    def receber_tcp1(self, buffer_size: int = 4096) -> bytes:
        if self.tcp1_socket is None:
            raise PlacaErro("TCP1 nao conectado.")
        return self.tcp1_socket.recv(buffer_size)

    def receber_tcp2(self, buffer_size: int = 4096) -> bytes:
        if self.tcp2_socket is None:
            raise PlacaErro("TCP2 nao conectado.")
        return self.tcp2_socket.recv(buffer_size)

    def receber_tcp1_texto(self, buffer_size: int = 4096) -> str:
        return self.receber_tcp1(buffer_size).decode("ascii", errors="replace")

    def receber_tcp2_texto(self, buffer_size: int = 4096) -> str:
        return self.receber_tcp2(buffer_size).decode("ascii", errors="replace")

    # -----------------------------
    # Fechamento
    # -----------------------------
    def fechar_tcp1(self) -> None:
        if self.tcp1_socket is not None:
            try:
                self.tcp1_socket.close()
            finally:
                self.tcp1_socket = None

    def fechar_tcp2(self) -> None:
        if self.tcp2_socket is not None:
            try:
                self.tcp2_socket.close()
            finally:
                self.tcp2_socket = None

    def fechar_udp(self) -> None:
        if self.udp_socket is not None:
            try:
                self.udp_socket.close()
            finally:
                self.udp_socket = None

    def fechar_tudo(self) -> None:
        self.fechar_tcp1()
        self.fechar_tcp2()
        self.fechar_udp()

    # -----------------------------
    # Context manager
    # -----------------------------
    def __enter__(self) -> "PlacaSECClient":
        return self

    def __exit__(self, exc_type, exc, tb) -> None:
        self.fechar_tudo()


def exemplo_uso() -> None:
    """
    Exemplo simples de teste de bancada.

    Fluxo:
    1. Verifica se a placa responde no UDP
    2. Abre TCP1 e TCP2
    3. Inicia o monitoramento UDP
    4. Envia mensagem para o display
    """
    with PlacaSECClient() as placa:
        print(f"Placa: {placa.ip}:{placa.udp_port}")

        try:
            resposta = placa.verificar_conexao()
            print("UDP OK")
            print("Resposta:", resposta.hex)
        except socket.timeout:
            print("Sem resposta ao comando de verificacao UDP.")

        try:
            status = placa.ler_status()
            print("Status lido com sucesso.")
            print("Funcao:", f"0x{status.funcao:02X}")
            print("Bytes:", status.bytes_status)
            print("TCP1 ativo:", status.tcp1_ativo)
            print("TCP2 ativo:", status.tcp2_ativo)
            print("Rele1 ativo:", status.rele1_ativo)
            print("Rele2 ativo:", status.rele2_ativo)
            print("LED2 ativo:", status.led2_ativo)
            print("LED3 ativo:", status.led3_ativo)
        except socket.timeout:
            print("Sem resposta ao comando de leitura de status.")
        except PlacaErro as exc:
            print(f"Nao foi possivel interpretar o status: {exc}")

        try:
            placa.conectar_todos_tcp()
            print("TCP1 e TCP2 conectados com sucesso.")
        except OSError as exc:
            print(f"Falha ao conectar TCP: {exc}")

        placa.iniciar_monitoramento()
        print("Comando de monitoramento enviado.")

        placa.preparar_display()
        placa.enviar_display("COMANDA OK", "TESTE BANCADA")
        print("Mensagem enviada ao display.")


def formatar_status(status: StatusPlaca) -> str:
    linhas = [
        f"Funcao: 0x{status.funcao:02X}",
        f"Bytes: {status.bytes_status}",
        f"TCP1 ativo: {status.tcp1_ativo}",
        f"TCP2 ativo: {status.tcp2_ativo}",
        f"Rele1 ativo: {status.rele1_ativo}",
        f"Rele2 ativo: {status.rele2_ativo}",
        f"LED2 ativo: {status.led2_ativo}",
        f"LED3 ativo: {status.led3_ativo}",
    ]

    extras = {
        "SER1 ativo": status.ser1_ativo,
        "SER2 ativo": status.ser2_ativo,
        "RB0 ativo": status.rb0_ativo,
        "RB1 ativo": status.rb1_ativo,
        "RB2 ativo": status.rb2_ativo,
        "RB3 ativo": status.rb3_ativo,
        "RG6 ativo": status.rg6_ativo,
        "H2 ativo": status.h2_ativo,
        "H3 ativo": status.h3_ativo,
        "E0 ativo": status.e0_ativo,
        "E1 ativo": status.e1_ativo,
        "G4 ativo": status.g4_ativo,
        "G5 ativo": status.g5_ativo,
        "Tempo rele1": status.tempo_rele1,
        "Tempo rele2": status.tempo_rele2,
    }

    for chave, valor in extras.items():
        if valor is not None:
            linhas.append(f"{chave}: {valor}")

    return "\n".join(linhas)


def comparar_status(antes: StatusPlaca, depois: StatusPlaca) -> str:
    campos = [
        ("tcp1_ativo", "TCP1 ativo"),
        ("tcp2_ativo", "TCP2 ativo"),
        ("rele1_ativo", "Relé 1 ativo"),
        ("rele2_ativo", "Relé 2 ativo"),
        ("led2_ativo", "LED2 ativo"),
        ("led3_ativo", "LED3 ativo"),
        ("ser1_ativo", "SER1 ativo"),
        ("ser2_ativo", "SER2 ativo"),
        ("rb0_ativo", "RB0 ativo"),
        ("rb1_ativo", "RB1 ativo"),
        ("rb2_ativo", "RB2 ativo"),
        ("rb3_ativo", "RB3 ativo"),
        ("rg6_ativo", "RG6 ativo"),
        ("h2_ativo", "H2 ativo"),
        ("h3_ativo", "H3 ativo"),
        ("e0_ativo", "E0 ativo"),
        ("e1_ativo", "E1 ativo"),
        ("g4_ativo", "G4 ativo"),
        ("g5_ativo", "G5 ativo"),
        ("tempo_rele1", "Tempo relé 1"),
        ("tempo_rele2", "Tempo relé 2"),
    ]
    linhas = []
    for atributo, rotulo in campos:
        valor_antes = getattr(antes, atributo)
        valor_depois = getattr(depois, atributo)
        if valor_antes != valor_depois:
            linhas.append(f"{rotulo}: {valor_antes} -> {valor_depois}")
    if not linhas:
        return "Nenhuma mudança detectada entre os dois status."
    return "\n".join(linhas)


def diagnostico_conectar_e_status(placa: PlacaSECClient) -> None:
    print("Lendo status antes de conectar TCP...")
    status_antes = placa.ler_status()
    print("\n--- STATUS ANTES ---")
    print(formatar_status(status_antes))

    print("\nConectando TCP1 e TCP2...")
    placa.conectar_todos_tcp()
    print("TCP1 e TCP2 conectados.")

    print("\nLendo status depois de conectar TCP...")
    status_depois = placa.ler_status()
    print("\n--- STATUS DEPOIS ---")
    print(formatar_status(status_depois))

    print("\n--- DIFERENCAS ---")
    print(comparar_status(status_antes, status_depois))
    print(
        "\nSe as LEDs físicas D1 e D4 acenderem exatamente nesse momento, "
        "compare principalmente os campos 'TCP1 ativo' e 'TCP2 ativo'."
    )


def conectar_hold(placa: PlacaSECClient) -> None:
    print("Conectando TCP1 e TCP2 e mantendo a sessao aberta...")
    placa.conectar_todos_tcp()
    print("TCP1 e TCP2 conectados.")
    print("Agora observe a placa fisica.")
    print("Se as LEDs D1 e D4 forem ligadas por conexao TCP persistente, elas devem acender agora.")
    input("Pressione Enter para desconectar e encerrar o teste...")
    placa.fechar_tcp1()
    placa.fechar_tcp2()
    print("TCP1 e TCP2 desconectados.")


def conectar_hold_watch(placa: PlacaSECClient, buffer_size: int = 4096, intervalo: float = 0.1, keep_alive_interval: float = 15.0) -> None:
    """
    Conecta TCP1 e TCP2, monitora trafego e envia keep-alive periodico.
    
    Args:
        placa: Cliente da placa SEC
        buffer_size: Tamanho do buffer de leitura
        intervalo: Timeout para leitura de dados (segundos)
        keep_alive_interval: Intervalo para enviar keep-alive (padrao: 15s para manter antes dos 30s de timeout)
    """
    print("Conectando TCP1 e TCP2 e mantendo a sessao aberta com monitoramento...")
    placa.conectar_todos_tcp()
    print("TCP1 e TCP2 conectados.")
    print("Monitorando trafego. Pressione Ctrl+C para encerrar.")
    print(f"Keep-alive sera enviado a cada {keep_alive_interval}s para manter conexao ativa.")

    if placa.tcp1_socket is not None:
        placa.tcp1_socket.settimeout(intervalo)
    if placa.tcp2_socket is not None:
        placa.tcp2_socket.settimeout(intervalo)

    ultimo_keep_alive = time.time()

    try:
        while True:
            agora = time.time()
            
            # Envia keep-alive se necessario
            if agora - ultimo_keep_alive >= keep_alive_interval:
                try:
                    placa.comando_io(b0=0, b1=0, b2=0, b3=0)
                    print(f"[KEEP-ALIVE] Comando enviado em {agora:.2f}")
                    ultimo_keep_alive = agora
                except Exception as exc:
                    print(f"[KEEP-ALIVE FALHA] {exc}")
            
            try:
                dados1 = placa.receber_tcp1(buffer_size)
                if dados1:
                    texto1 = dados1.decode("ascii", errors="replace")
                    print(f"[TCP1 HEX] {placa._hex(dados1)}")
                    print(f"[TCP1 TXT] {texto1}")
            except socket.timeout:
                pass
            except PlacaErro:
                pass

            try:
                dados2 = placa.receber_tcp2(buffer_size)
                if dados2:
                    texto2 = dados2.decode("ascii", errors="replace")
                    print(f"[TCP2 HEX] {placa._hex(dados2)}")
                    print(f"[TCP2 TXT] {texto2}")
            except socket.timeout:
                pass
            except PlacaErro:
                pass
    except KeyboardInterrupt:
        print("\nMonitoramento interrompido pelo usuario.")
    finally:
        placa.fechar_tcp1()
        placa.fechar_tcp2()
        print("TCP1 e TCP2 desconectados.")


def executar_acao_basica(placa: PlacaSECClient, acao: str, valor: Optional[str] = None) -> None:
    if acao == "verificar":
        resposta = placa.verificar_conexao()
        print("Resposta UDP:", resposta.hex)
    elif acao == "status":
        print(formatar_status(placa.ler_status()))
    elif acao == "diag_tcp_status":
        diagnostico_conectar_e_status(placa)
    elif acao == "conectar":
        placa.conectar_todos_tcp()
        print("TCP1 e TCP2 conectados.")
    elif acao == "conectar_hold":
        conectar_hold(placa)
    elif acao == "conectar_hold_watch":
        conectar_hold_watch(placa)
    elif acao == "monitorar":
        placa.iniciar_monitoramento()
        print("Monitoramento UDP iniciado.")
    elif acao == "display":
        linha1 = input("Linha 1: ").strip()
        linha2 = input("Linha 2: ").strip()
        placa.preparar_display()
        placa.enviar_display(linha1, linha2)
        print("Texto enviado ao display.")
    elif acao == "rele1_on":
        placa.ligar_rele1()
        print("Comando de ligar rele 1 enviado.")
    elif acao == "rele1_off":
        placa.desligar_rele1()
        print("Comando de desligar rele 1 enviado.")
    elif acao == "rele2_on":
        placa.ligar_rele2()
        print("Comando de ligar rele 2 enviado.")
    elif acao == "rele2_off":
        placa.desligar_rele2()
        print("Comando de desligar rele 2 enviado.")
    elif acao == "rele1_temp":
        tempo = int(valor if valor is not None else input("Tempo rele 1 (0-255): ").strip())
        placa.temporizar_rele1(tempo)
        print(f"Comando temporizado do rele 1 enviado com tempo {tempo}.")
    elif acao == "rele2_temp":
        tempo = int(valor if valor is not None else input("Tempo rele 2 (0-255): ").strip())
        placa.temporizar_rele2(tempo)
        print(f"Comando temporizado do rele 2 enviado com tempo {tempo}.")
    elif acao == "led2_on":
        placa.ligar_led2()
        print("Comando de ligar LED2 enviado.")
    elif acao == "led2_off":
        placa.desligar_led2()
        print("Comando de desligar LED2 enviado.")
    elif acao == "led3_on":
        placa.ligar_led3()
        print("Comando de ligar LED3 enviado.")
    elif acao == "led3_off":
        placa.desligar_led3()
        print("Comando de desligar LED3 enviado.")
    elif acao == "tcp1_ler":
        placa.conectar_tcp1()
        print("TCP1:", placa.receber_tcp1_texto())
    elif acao == "tcp2_ler":
        placa.conectar_tcp2()
        print("TCP2:", placa.receber_tcp2_texto())
    elif acao == "tcp1_enviar":
        placa.conectar_tcp1()
        texto = valor if valor is not None else input("Texto TCP1: ")
        placa.enviar_tcp1(texto)
        print("Texto enviado em TCP1.")
    elif acao == "tcp2_enviar":
        placa.conectar_tcp2()
        texto = valor if valor is not None else input("Texto TCP2: ")
        placa.enviar_tcp2(texto)
        print("Texto enviado em TCP2.")
    else:
        raise PlacaErro(f"Acao desconhecida: {acao}")


def menu_interativo(placa: PlacaSECClient) -> None:
    opcoes = {
        "1": ("Verificar conexao UDP", "verificar"),
        "2": ("Ler status da placa", "status"),
        "3": ("Conectar TCP1 e TCP2", "conectar"),
        "4": ("Diagnostico: conectar e comparar status", "diag_tcp_status"),
        "5": ("Conectar e segurar TCP aberto", "conectar_hold"),
        "6": ("Conectar e monitorar TCP em tempo real", "conectar_hold_watch"),
        "7": ("Iniciar monitoramento UDP", "monitorar"),
        "8": ("Enviar mensagem ao display", "display"),
        "9": ("Ligar rele 1", "rele1_on"),
        "10": ("Desligar rele 1", "rele1_off"),
        "11": ("Ligar rele 2", "rele2_on"),
        "12": ("Desligar rele 2", "rele2_off"),
        "13": ("Temporizar rele 1", "rele1_temp"),
        "14": ("Temporizar rele 2", "rele2_temp"),
        "15": ("Ligar LED2", "led2_on"),
        "16": ("Desligar LED2", "led2_off"),
        "17": ("Ligar LED3", "led3_on"),
        "18": ("Desligar LED3", "led3_off"),
        "19": ("Ler TCP1", "tcp1_ler"),
        "20": ("Ler TCP2", "tcp2_ler"),
        "21": ("Enviar TCP1", "tcp1_enviar"),
        "22": ("Enviar TCP2", "tcp2_enviar"),
        "0": ("Sair", "sair"),
    }

    while True:
        print("\n=== TESTE PLACA SEC ===")
        print(f"IP: {placa.ip} | UDP: {placa.udp_port} | TCP1: {placa.tcp1_port} | TCP2: {placa.tcp2_port}")
        for chave, (descricao, _) in opcoes.items():
            print(f"{chave}. {descricao}")

        escolha = input("Escolha uma opcao: ").strip()
        if escolha not in opcoes:
            print("Opcao invalida.")
            continue

        descricao, acao = opcoes[escolha]
        if acao == "sair":
            print("Encerrando.")
            break

        print(f"\nExecutando: {descricao}")
        try:
            executar_acao_basica(placa, acao)
        except (PlacaErro, OSError, socket.timeout, ValueError) as exc:
            print(f"Falha: {exc}")


def criar_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="Cliente de bancada para teste TCP/UDP da placa SEC.")
    parser.add_argument("--ip", default=DEFAULT_IP, help="IP da placa.")
    parser.add_argument("--udp-port", type=int, default=DEFAULT_UDP_PORT, help="Porta UDP.")
    parser.add_argument("--tcp1-port", type=int, default=DEFAULT_TCP1_PORT, help="Porta TCP1.")
    parser.add_argument("--tcp2-port", type=int, default=DEFAULT_TCP2_PORT, help="Porta TCP2.")
    parser.add_argument("--timeout", type=float, default=3.0, help="Timeout de rede em segundos.")
    parser.add_argument(
        "acao",
        nargs="?",
        default="cli",
        choices=[
            "cli",
            "verificar",
            "status",
            "diag_tcp_status",
            "conectar",
            "conectar_hold",
            "conectar_hold_watch",
            "monitorar",
            "display",
            "rele1_on",
            "rele1_off",
            "rele2_on",
            "rele2_off",
            "rele1_temp",
            "rele2_temp",
            "led2_on",
            "led2_off",
            "led3_on",
            "led3_off",
            "tcp1_ler",
            "tcp2_ler",
            "tcp1_enviar",
            "tcp2_enviar",
            "exemplo",
        ],
        help="Acao a executar. O padrao eh abrir a CLI interativa.",
    )
    parser.add_argument("--valor", help="Valor auxiliar para algumas acoes, como texto TCP ou tempo temporizado.")
    return parser


def main() -> None:
    parser = criar_parser()
    args = parser.parse_args()

    with PlacaSECClient(
        ip=args.ip,
        udp_port=args.udp_port,
        tcp1_port=args.tcp1_port,
        tcp2_port=args.tcp2_port,
        timeout=args.timeout,
    ) as placa:
        if args.acao == "cli":
            menu_interativo(placa)
            return
        if args.acao == "exemplo":
            exemplo_uso()
            return
        try:
            executar_acao_basica(placa, args.acao, args.valor)
        except (PlacaErro, OSError, socket.timeout, ValueError) as exc:
            raise SystemExit(f"Falha: {exc}") from exc


if __name__ == "__main__":
    main()
