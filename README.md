<div align="center">

<img src="docs/assets/banner-16bit.png" alt="Pomodoro Widget - 16-Bit Edition" width="840" />

<br />

![.NET 8](https://img.shields.io/badge/.NET_8-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23_WinForms-239120?style=for-the-badge&logo=csharp&logoColor=white)
![WebView2](https://img.shields.io/badge/WebView2-0078D7?style=for-the-badge&logo=microsoftedge&logoColor=white)
![Windows](https://img.shields.io/badge/Windows_10%2F11-1E1E2E?style=for-the-badge&logo=windows11&logoColor=F5CE76)
![Pixel Art](https://img.shields.io/badge/Style-16--Bit_Pixel_Art-FF6B6B?style=for-the-badge)

<br />

> **Um widget de temporizador Pomodoro leve, flutuante e sempre no topo para Windows — construído com .NET 8 + WebView2, 9 temas instantâneos, alerta sonoro embutido e identidade pixel art.**

<br />

<img src="docs/assets/demo.gif" alt="Demonstração animada do Pomodoro Widget em 16-bits" width="640" />

</div>

<p align="center">
  <img src="docs/assets/divider-16bit.png" alt="Divisor 16-bits" width="840" />
</p>

## Sobre o Projeto

O **Pomodoro Widget** nasceu para ajudar no foco durante estudos, programação e trabalho sem pesar no computador. Em vez de empacotar um navegador inteiro (como soluções pesadas em Electron), ele usa o **Microsoft WebView2** nativo do Windows sobre um host enxuto em **C# / .NET 8 WinForms**, mantendo o aplicativo rápido, compacto e com visual moderno de janela flutuante.

### Destaques

| Recurso | Descrição |
| :--- | :--- |
| **Sempre no Topo + Auto-Minimizar** | Fica visível sobre outras janelas enquanto em foco e **minimiza automaticamente ao clicar fora** do widget. |
| **Janela Widget Nativa** | Sem barra de título padrão do Windows, cantos arredondados via DWM, sombra projetada, arrastável pela barra superior e redimensionável pelas **8 bordas e cantos**. |
| **Ciclos Pomodoro Completos** | Foco, Descanso Curto e Descanso Longo configuráveis (padrão `25 / 5 / 15 min` com `4 ciclos`), com anel SVG de progresso em tempo real. |
| **9 Temas Instantâneos** | Troca de tema em tempo real com visualização imediata e persistência automática no `localStorage`. |
| **Alerta Sonoro Embutido** | Toca áudio local (`web/assets/Zelda.mp3`) por até 30 segundos ao concluir cada fase, com slider de volume, botão de teste e alerta pulsante de **Parar**. |
| **Instância Única** | Protegido por `Mutex`: ao abrir novamente, restaura e traz para frente a janela já aberta. |
| **Ícone Pixel Art** | Ícone de tomate em pixel art (`icon.ico` e `web/icon.png`) gerado via script Python (`create_pixel_icon.py`). |

<p align="center">
  <img src="docs/assets/divider-16bit.png" alt="Divisor 16-bits" width="840" />
</p>

## Vitrine de Temas

O widget inclui **9 paletas prontas** que podem ser trocadas ao vivo no painel de configurações (`⚙`):

<div align="center">
  <img src="docs/assets/themes-16bit.png" alt="Vitrine dos 9 temas em estilo 16-bits" width="840" />
</div>

<br />

| Tema | Paleta Principal | Destaque |
| :--- | :--- | :--- |
| **Escuro** *(padrão)* | `#1e1e2e` / `#28283c` | `#ff6b6b` & `#ffa94d` |
| **Claro** | `#f5f5f7` / `#e8e8ee` | `#e8505b` & `#f0804a` |
| **Anime** | `#2a0a3a` / `#431a5e` | `#ff5ab6` & `#9b5cff` |
| **Jogos** | `#0a0e14` / `#111826` | `#39ff14` & `#00e0ff` |
| **Natureza** | `#1b3a2b` / `#2d5240` | `#7bc96f` & `#d9b86a` |
| **Cores** | `#5b2a86` / `#2a6ca8` | `#ffd93d` & `#ff6bd6` |
| **Tech** | `#0d1b2a` / `#1b2a3a` | `#00b4d8` & `#48cae4` |
| **Japão** | `#2b1416` / `#3d1a1d` | `#bc002d` & `#e4546a` |
| **Brasil** | `#0f3d1e` / `#145a2b` | `#ffdf00` & `#009c3b` |

<p align="center">
  <img src="docs/assets/divider-16bit.png" alt="Divisor 16-bits" width="840" />
</p>

## Como Executar e Compilar

### Pré-requisitos

- **Windows 10 ou 11**
- **[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)** (para compilar e rodar a partir do código-fonte)
- **Microsoft Edge WebView2 Runtime** (já vem instalado por padrão no Windows 11 e na maioria dos Windows 10)
- *(Opcional)* **Python 3 + Pillow** caso queira regenerar o ícone pixel art (`pip install pillow`)

### Rodando em modo desenvolvimento

```powershell
git clone https://github.com/davisantanadev/PomodoroWidget.git
cd PomodoroWidget
dotnet run
```

### Gerando build de distribuição (Release)

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o ./dist
```

O executável `PomodoroWidget.exe` será gerado em `./dist` junto com a pasta `web/` e o ícone `icon.ico`.

<p align="center">
  <img src="docs/assets/divider-16bit.png" alt="Divisor 16-bits" width="840" />
</p>

## Arquitetura e Estrutura do Projeto

```text
PomodoroWidget/
├── Program.cs                 # Host WinForms, Mutex (instância única), DWM, resize/drag e ponte WebView2
├── PomodoroWidget.csproj      # Configuração do projeto .NET 8 (WinExe) e empacotamento da pasta web/
├── app.manifest               # Suporte a DPI PerMonitorV2 no Windows
├── icon.ico                   # Ícone multi-resolução (16px a 256px) em pixel art
├── app_preview.png            # Preview 256x256 do tomate pixel art
├── create_pixel_icon.py       # Gerador do ícone pixel art em Python (Pillow)
├── docs/
│   └── assets/                # Banner, divisores, vitrine de temas e GIF de demonstração (16-bits)
└── web/
    ├── index.html             # Estrutura do widget e painel de configurações
    ├── styles.css             # Layout responsivo, animações e definição dos 9 temas
    ├── renderer.js            # Lógica do timer, ciclos, persistência, áudio e comunicação com o host
    ├── icon.png               # Ícone pixel art exibido na barra superior do widget
    └── assets/
        └── Zelda.mp3          # Áudio de alerta ao finalizar cada ciclo
```

### Comunicação Host ↔ Interface

A interface web roda mapeada no host virtual local `https://app/index.html` dentro do `CoreWebView2` e se comunica com a janela nativa Win32 via `window.chrome.webview.postMessage(...)`:

- `drag` → inicia o arraste nativo da janela (`WM_NCLBUTTONDOWN` + `HTCAPTION`)
- `resize:<direção>` → redimensionamento fluido pelas 8 bordas/cantos (`left`, `right`, `top`, `bottom`, `top-left`, `top-right`, `bottom-left`, `bottom-right`)
- `minimize` / `close` → controle direto da janela nativa
- `toggleTop:on` / `toggleTop:off` → alterna o estado `TopMost`

<p align="center">
  <img src="docs/assets/divider-16bit.png" alt="Divisor 16-bits" width="840" />
</p>

## Personalização

- **Trocar o som do alarme:** substitua o arquivo `web/assets/Zelda.mp3` por qualquer outro `.mp3` mantendo o nome (ou atualize o atributo `src` da tag `<audio id="alarmAudio">` em `web/index.html`).
- **Criar um novo tema:** adicione um bloco `[data-theme="meu-tema"]` em `web/styles.css` definindo `--bg`, `--bg2`, `--fg`, `--muted`, `--accent`, `--accent2` e `--ring-bg`, e inclua a `<option>` correspondente no `<select id="cfgTheme">` em `web/index.html`.
- **Editar o ícone pixel art:** altere a matriz `PIXELS_RAW` em `create_pixel_icon.py` e execute `python create_pixel_icon.py`.

<p align="center">
  <img src="docs/assets/divider-16bit.png" alt="Divisor 16-bits" width="840" />
</p>

<div align="center">
  <img src="app_preview.png" alt="Tomate Pixel Art" width="48" />
  <br />
  <sub>Feito com foco e nostalgia 16-bits por <a href="https://github.com/davisantanadev">Davi Santana</a></sub>
</div>
