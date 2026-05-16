export function WelcomeScreen() {
  return (
    <div className="fixed inset-0 z-[9999] flex flex-col items-center justify-center bg-gradient-to-br from-dark-800 to-dark-900">
      <div className="relative flex flex-col items-center gap-7 px-8 text-center animate-fade-in">
        <div className="relative flex h-28 w-28 items-center justify-center rounded-2xl bg-white shadow-xl ring-1 ring-white/20">
          <img
            src="/icon-comanda.ico"
            alt="MH Acesso"
            className="h-16 w-16 object-contain"
            onError={(e) => {
              const target = e.target as HTMLImageElement;
              target.style.display = 'none';
              const parent = target.parentElement;
              if (parent) {
                parent.innerHTML = '<div class="w-16 h-16 bg-primary-500 rounded-xl flex items-center justify-center"><span class="text-2xl font-bold text-dark-950">MH</span></div>';
              }
            }}
          />
        </div>

        <div>
          <h1 className="text-3xl font-bold text-white">Bem-vindo ao MH Acesso</h1>
          <p className="mt-3 text-base text-dark-300">Preparando o sistema para você</p>
        </div>
      </div>
    </div>
  );
}
