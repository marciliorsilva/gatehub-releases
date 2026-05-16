import { useState } from 'react';
import { CheckCircle, XCircle, X } from 'lucide-react';

interface ResultadoAbertura {
  sucesso: boolean;
  mensagem: string;
  usoId?: number;
}

interface ResultadoAberturaModalProps {
  resultado: ResultadoAbertura;
  onClose: () => void;
}

/**
 * Modal de resultado da abertura de comanda
 * Exibe feedback visual claro de sucesso ou erro
 */
export function ResultadoAberturaModal({ resultado, onClose }: ResultadoAberturaModalProps) {
  return (
    <div className="fixed inset-0 bg-black/50 backdrop-blur-sm flex items-center justify-center z-50 p-4 animate-fade-in">
      <div className="bg-white rounded-2xl max-w-sm w-full shadow-2xl animate-scale-in overflow-hidden">
        {/* Ícone de status */}
        <div className={`py-8 flex flex-col items-center ${
          resultado.sucesso ? 'bg-success-50' : 'bg-error-50'
        }`}>
          <div className={`w-20 h-20 rounded-full flex items-center justify-center mb-4 ${
            resultado.sucesso ? 'bg-success-100' : 'bg-error-100'
          }`}>
            {resultado.sucesso ? (
              <CheckCircle className="w-12 h-12 text-success-600" />
            ) : (
              <XCircle className="w-12 h-12 text-error-600" />
            )}
          </div>
          
          <h3 className={`text-xl font-bold ${
            resultado.sucesso ? 'text-success-800' : 'text-error-800'
          }`}>
            {resultado.sucesso ? 'Comanda Aberta!' : 'Erro ao Abrir'}
          </h3>
        </div>

        {/* Mensagem */}
        <div className="p-6 text-center">
          <p className="text-gray-600">{resultado.mensagem}</p>
          
          {resultado.sucesso && resultado.usoId && (
            <p className="text-xs text-gray-400 mt-2">
              ID do uso: {resultado.usoId}
            </p>
          )}
        </div>

        {/* Botão de fechar */}
        <div className="px-6 pb-6">
          <button
            onClick={onClose}
            className={`w-full py-3 rounded-xl font-semibold transition-colors ${
              resultado.sucesso 
                ? 'bg-success-500 text-white hover:bg-success-600' 
                : 'bg-gray-200 text-gray-700 hover:bg-gray-300'
            }`}
          >
            {resultado.sucesso ? 'OK' : 'Tentar Novamente'}
          </button>
        </div>
      </div>
    </div>
  );
}
