<div align="center">
  <a href="https://github.com/lay295/TwitchDownloader">
    <img src="TwitchDownloaderWPF/Images/Logo.png" alt="Logo" width="80" height="80">
  </a>
  <h3 align="center">Twitch Downloader</h3>
  <div align="center">
    Transferência de VODs/clips/chat da Twitch e renderização de chat
    <br />
    <br />
    <a href="https://github.com/lay295/TwitchDownloader/issues">Reportar um erro</a>
  </div>
</div>

**Este README pode estar desatualizado. Em caso de dúvida, consulta a versão em [inglês](README.md).**

## O que faz?

- Transfere VODs da Twitch
- Transfere clips da Twitch
- Transfere o chat de VODs e clips, num [JSON com toda a informação original](https://github.com/lay295/TwitchDownloader/files/13495494/ExampleMoonMoonJsonFile.json), num ficheiro HTML para o navegador ou num [ficheiro de texto simples](https://github.com/lay295/TwitchDownloader/files/13495523/ExampleMoonMoonTextFile.txt)
- Atualiza o conteúdo de um ficheiro JSON de chat gerado anteriormente, com a opção de o guardar noutro formato
- Usa um ficheiro JSON de chat gerado anteriormente para renderizar o chat com os emojis Twitter Twemoji ou Google Noto Color e com emotes estáticos e animados do BTTV, FFZ e 7TV

### Exemplo de renderização de chat

<https://user-images.githubusercontent.com/1060681/197653099-c3fd12c2-f03a-4580-84e4-63ce3f36be8d.mp4>

# GUI

## Windows WPF

![](https://i.imgur.com/bLegxGX.gif)

### [Vê aqui a documentação completa do WPF](TwitchDownloaderWPF/README.md)

### Funcionalidades

A GUI WPF para Windows tem todas as funções principais do programa, além de algumas funções extra para facilitar a utilização:

- Pôr várias tarefas de transferência/renderização em fila para correrem em simultâneo
- Criar uma lista de tarefas de transferência a partir de uma lista de links de VODs/clips
- Procurar e transferir vários VODs/clips de qualquer streamer sem sair da aplicação

### Suporte para vários idiomas

A GUI WPF para Windows está disponível em vários idiomas, graças às traduções da comunidade. Consulta a [secção Localization](TwitchDownloaderWPF/README.md#localization) do [README do WPF](TwitchDownloaderWPF/README.md) para mais detalhes.

### Temas

A GUI WPF para Windows inclui um tema claro e um tema escuro, com a opção de mudar automaticamente de acordo com o tema atual do Windows. Também suporta temas criados pelos utilizadores! Consulta a [secção Theming](TwitchDownloaderWPF/README.md#theming) do [README do WPF](TwitchDownloaderWPF/README.md) para mais detalhes.

### Demonstração em vídeo

<https://www.youtube.com/watch?v=0W3MhfhnYjk>
(versão mais antiga, o conceito é o mesmo)

## Linux?

Experimenta o twitch-downloader-gui no [GitHub](https://github.com/mohad12211/twitch-downloader-gui) ou no [AUR](https://aur.archlinux.org/packages/twitch-downloader-gui), uma GUI para Linux que usa a CLI.

## MacOS?

Ainda não há nenhuma GUI para MacOS :(

# CLI

### [Vê aqui a documentação completa da CLI](TwitchDownloaderCLI/README.md)

A CLI é multiplataforma e tem as funções principais do programa. Funciona em Windows, Linux e MacOS<sup>*</sup>.

<sup>*Só foi testada em Macs com processador Intel</sup>

Com a CLI, é possível automatizar o processamento de vídeos com scripts externos. Por exemplo, podes copiar e colar o código abaixo num ficheiro `.bat` no Windows para transferir um VOD e o respetivo chat e, depois, renderizar o chat, tudo a partir de um único valor introduzido.

```bat
@echo off
set /p vodid="Enter VOD ID: "
TwitchDownloaderCLI.exe videodownload --id %vodid% --ffmpeg-path "ffmpeg.exe" -o %vodid%.mp4
TwitchDownloaderCLI.exe chatdownload --id %vodid% -o %vodid%_chat.json -E
TwitchDownloaderCLI.exe chatrender -i %vodid%_chat.json -h 1080 -w 422 --framerate 30 --update-rate 0 --font-size 18 -o %vodid%_chat.mp4
```

## Windows – Primeiros passos

1. Vai a [Releases](https://github.com/lay295/TwitchDownloader/releases/) e transfere a versão mais recente para Windows, ou [compila a partir do código-fonte](#building-from-source).
2. Extrai o `TwitchDownloaderCLI.exe`.
3. Navega até à pasta onde extraíste o executável:

```
cd C:\folder\containing\TwitchDownloaderCLI
```

4. Se não tiveres o FFmpeg, podes instalá-lo com o [gestor de pacotes Chocolatey](https://community.chocolatey.org/), obtê-lo como ficheiro autónomo em [ffmpeg.org](https://ffmpeg.org/download.html) ou usar o próprio TwitchDownloaderCLI:

```
TwitchDownloaderCLI.exe ffmpeg --download
```

5. Já podes começar a usar o TwitchDownloaderCLI, por exemplo:

```
TwitchDownloaderCLI.exe videodownload --id <vod-id-here> -o out.mp4
```

Encontras mais exemplos de comandos no [README da CLI](TwitchDownloaderCLI/README.md#example-commands).

## Linux – Primeiros passos

1. Algumas distribuições, como o Linux Alpine, não têm tipos de letra para alguns idiomas (árabe, persa, tailandês, etc.). Se for o teu caso, instala famílias de tipos de letra adicionais, como a [Noto](https://fonts.google.com/noto/specimen/Noto+Sans), ou consulta a página da wiki da tua distribuição sobre tipos de letra, que pode ter um comando de instalação para esta situação, como a página de [tipos de letra do Linux Alpine](https://wiki.alpinelinux.org/wiki/Fonts).
2. Certifica-te de que o `fontconfig` e o `libfontconfig1` estão instalados. No Ubuntu: `apt-get install fontconfig libfontconfig1`.
3. Vai a [Releases](https://github.com/lay295/TwitchDownloader/releases/) e transfere o binário mais recente para Linux, usa o [pacote AUR](https://aur.archlinux.org/packages/twitch-downloader-bin/) no Arch Linux, ou [compila a partir do código-fonte](#building-from-source).
4. Extrai o `TwitchDownloaderCLI`.
5. Navega até à pasta onde extraíste o binário:

```
cd directory/containing/TwitchDownloaderCLI
```

6. Dá permissões de execução ao binário:

```
sudo chmod +x TwitchDownloaderCLI
```

7. a) Se não tiveres o FFmpeg, o ideal é instalá-lo em todo o sistema com o gestor de pacotes da tua distribuição, mas também podes obtê-lo como ficheiro autónomo em [ffmpeg.org](https://ffmpeg.org/download.html) ou usar o próprio TwitchDownloaderCLI:

```
./TwitchDownloaderCLI ffmpeg --download
```

7. b) Se o transferiste como ficheiro autónomo, também tens de lhe dar permissões de execução com:

```
sudo chmod +x ffmpeg
```

8. Já podes começar a usar o TwitchDownloaderCLI, por exemplo:

```
./TwitchDownloaderCLI videodownload --id <vod-id-here> -o out.mp4
```

Encontras mais exemplos de comandos no [README da CLI](TwitchDownloaderCLI/README.md#example-commands).

## MacOS – Primeiros passos

1. Se o teu dispositivo tiver um processador Apple Silicon da série M, transfere o binário arm64. Se quiseres usar o binário x64 num Apple Silicon, tens de o executar numa sessão de terminal a correr no Rosetta 2:

```
arch -x86_64 zsh
```

2. Vai a [Releases](https://github.com/lay295/TwitchDownloader/releases/) e transfere o binário mais recente para MacOS, ou [compila a partir do código-fonte](#building-from-source).
3. Extrai o `TwitchDownloaderCLI`.
4. Navega até à pasta onde extraíste o binário:

```
cd directory/containing/TwitchDownloaderCLI
```

5. Dá permissões de execução ao binário no terminal:

```
chmod +x TwitchDownloaderCLI
```

6. a) Se não tiveres o FFmpeg, podes instalá-lo em todo o sistema com o [gestor de pacotes Homebrew](https://brew.sh/), obtê-lo como ficheiro autónomo em [ffmpeg.org](https://ffmpeg.org/download.html) ou usar o próprio TwitchDownloaderCLI:

```
./TwitchDownloaderCLI ffmpeg --download
```

6. b) Se o transferiste como ficheiro autónomo, também tens de lhe dar permissões de execução com:

```
chmod +x ffmpeg
```

7. Já podes começar a usar o TwitchDownloaderCLI, por exemplo:

```
./TwitchDownloaderCLI videodownload --id <vod-id-here> -o out.mp4
```

Encontras mais exemplos de comandos no [README da CLI](TwitchDownloaderCLI/README.md#example-commands).

<a id="building-from-source"></a>

# Compilar a partir do código-fonte

## Requisitos

- [SDK do .NET 10.0.x](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- Cerca de 1 GB de espaço em disco

## Instruções de compilação

1. Clona o repositório:

```
git clone https://github.com/lay295/TwitchDownloader.git
```

2. Navega até à pasta da solução:

```
cd TwitchDownloader
```

3. Restaura a solução:

```
dotnet restore
```

- Em dispositivos que não sejam Windows, pode ser preciso indicar explicitamente o projeto a restaurar, por exemplo `dotnet restore TwitchDownloaderCLI`

4. a) Compila a GUI:

```
dotnet publish TwitchDownloaderWPF -p:PublishProfile=Windows
```

4. b) Compila a CLI:

```
dotnet publish TwitchDownloaderCLI -p:PublishProfile=<Profile>
```

- Perfis disponíveis: `Windows`, `Linux`, `LinuxAlpine`, `LinuxArm`, `LinuxArm64`, `MacOS`, `MacOSArm64`

5. a) Navega até à pasta de compilação da GUI:

```
cd TwitchDownloaderWPF/bin/Release/net10.0-windows/publish/win-x64
```

5. b) Navega até à pasta de compilação da CLI:

```
cd TwitchDownloaderCLI/bin/Release/net10.0/publish
```

# Créditos de terceiros

As renderizações de chat são feitas com [SkiaSharp](https://github.com/mono/SkiaSharp) e [HarfBuzzSharp](https://github.com/mono/SkiaSharp) © Microsoft Corporation.

As renderizações de chat são codificadas, e as transferências de vídeo finalizadas, com o [FFmpeg](https://ffmpeg.org/) © The FFmpeg developers.

As renderizações de chat podem usar o [Noto Color Emoji](https://github.com/googlefonts/noto-emoji) © Google and contributors.

As renderizações de chat podem usar o [Twemoji](https://github.com/jdecked/twemoji) © Twitter and contributors.

Os binários do FFmpeg incluídos são obtidos em [gyan.dev](https://www.gyan.dev/ffmpeg/) © Gyan Doshi.

Os binários do FFmpeg obtidos durante a execução são transferidos com o [Xabe.FFmpeg.Downloader](https://github.com/tomaszzmuda/Xabe.FFmpeg) © Xabe.

As exportações de chat em HTML usam o tipo de letra _Inter_, alojado pela [Google Fonts API](https://fonts.google.com/) © Google.

Para a lista completa de bibliotecas externas utilizadas, consulta o [THIRD-PARTY-LICENSES.txt](./TwitchDownloaderCore/Resources/THIRD-PARTY-LICENSES.txt).

# Licença

[MIT](./LICENSE.txt)

O TwitchDownloader não tem qualquer ligação à Twitch Interactive, Inc. nem às suas afiliadas.
