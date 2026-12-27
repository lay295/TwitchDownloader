# TwitchDownloaderWPF

Uma aplicação de ambiente de trabalho WPF para Windows que tem as funções principais do programa, com várias funcionalidades extra para facilitar a utilização.

**Este README pode estar desatualizado. Em caso de dúvida, consulta a versão em [inglês](README.md).**

## Índice

- [TwitchDownloaderWPF](#twitchdownloaderwpf)
  - [Índice](#índice)
  - [Utilização](#utilização)
    - [Transferência de VOD](#transferência-de-vod)
    - [Transferência de clip](#transferência-de-clip)
    - [Transferência de chat](#transferência-de-chat)
    - [Atualizador de chat](#atualizador-de-chat)
    - [Renderização de chat](#renderização-de-chat)
      - [Geral](#geral)
      - [Renderização](#renderização)
      - [Escala](#escala)
      - [Codificação](#codificação)
      - [FFmpeg](#ffmpeg)
      - [Otimizar a velocidade de renderização](#otimizar-a-velocidade-de-renderização)
    - [Fila de tarefas](#fila-de-tarefas)
    - [Definições](#definições)
  - [Resolução de problemas](#resolução-de-problemas)
    - [Problemas que não são erros](#problemas-que-não-são-erros)
    - [Erros comuns](#erros-comuns)
    - [Erros invulgares](#erros-invulgares)
  - [Tradução](#tradução)
  - [Temas](#temas)

---

## Utilização

A maioria das páginas tem, do lado esquerdo da janela, uma área de informação com a miniatura (se existir), o streamer, a data de criação e o título do VOD/clip. Ao centro da janela ficam as opções da tarefa e, do lado direito, uma área com o registo de eventos.

### Transferência de VOD

Transfere um VOD ou um destaque de uma transmissão da Twitch.

![Figura 1.1](Images/vodExample.png)
<br><sup>*Figura 1.1*</sup>

Para começar, introduz um link ou ID válido de um VOD ou destaque. Se o VOD ou destaque for privado ou exclusivo para subscritores, é necessário um token OAuth de uma conta com acesso ao vídeo. A partir daí, as opções de transferência ficam disponíveis e podes personalizar a tarefa.

**Qualidade**: Seleciona a qualidade da transferência e mostra uma estimativa do tamanho do ficheiro. Por vezes, a Twitch chama "Source" à qualidade mais alta, em vez de usar o formato habitual da resolução (1080p60, no caso da figura 1.1).

**Modo de corte**: Define como o vídeo é cortado. Os vídeos cortados com o corte exato podem, raramente, ter pequenas falhas de vídeo/áudio nos primeiros/últimos segundos. O corte seguro garante que não há falhas, mas pode resultar num vídeo ligeiramente mais longo.

**Cortar**: Define a hora de início e de fim para cortar a transferência do vídeo, no formato \[horas\] \[minutos\] \[segundos\]. Cortar o vídeo torna a transferência mais pequena.

**Threads de transferência**: O número de threads de transferência em paralelo a usar.

**OAuth**: O token de autorização que permite transferir VODs ou destaques privados ou exclusivos para subscritores. É exigido por nós e pela Twitch para impedir transferências não autorizadas de conteúdo pago ou privado. Vê como obter o teu token OAuth neste vídeo: [https://youtu.be/1MBsUoFGuls](https://www.youtube.com/watch?v=1MBsUoFGuls). <ins>**NÃO PARTILHES O TEU TOKEN OAUTH COM NINGUÉM**</ins>

**Transferir**: Inicia a tarefa de transferência. Se, em vez disso, abrires o menu da seta, podes enviá-la para a [Fila de tarefas](#fila-de-tarefas) com a opção *Adicionar à fila*. As opções de transferência atuais são usadas nos dois casos.

### Transferência de clip

Transfere um clip da Twitch.

![Figura 2.1](Images/clipExample.png)
<br><sup>*Figura 2.1*</sup>

Para começar, introduz um link ou ID válido de um clip. A partir daí, as opções de transferência ficam disponíveis e podes personalizar a tarefa.

**Qualidade**: Seleciona a qualidade do clip antes de o transferir.

**Codificar metadados**: Grava no ficheiro mp4 final, com o FFmpeg, metadados do clip como a data de emissão e o ID do clip.

**Transferir**: Inicia a tarefa de transferência. Se, em vez disso, abrires o menu da seta, podes enviá-la para a [Fila de tarefas](#fila-de-tarefas) com a opção *Adicionar à fila*. As opções de transferência atuais são usadas nos dois casos.

### Transferência de chat

Transfere o chat de um VOD, destaque ou clip.

![Figura 3.1](Images/chatdownload1Example.png)
<br><sup>*Figura 3.1*</sup>

![Figura 3.2](Images/chatdownload2Example.png)
<br><sup>*Figura 3.2*</sup>

Para começar, introduz um link ou ID válido de um VOD, destaque ou clip. A partir daí, as opções de transferência ficam disponíveis e podes personalizar a tarefa. Se o VOD ou destaque for privado ou exclusivo para subscritores, não é possível transferir o chat. É uma limitação da API da Twitch, não do TwitchDownloader.

**Formato de transferência**: O formato do ficheiro em que o chat transferido é guardado.

- `JSON` gera uma versão completa do chat, que pode ser usada para atualizar e renderizar.
- `Text` gera uma versão em texto simples do chat, ideal para ler enquanto vês um VOD.
- `HTML` gera uma página web local que imita o aspeto do site da Twitch.

**Compressão** (só JSON): Comprime o JSON gerado com o padrão de compressão GZip, o que reduz o tamanho do ficheiro em 40-90%. Não é recomendado se quiseres editar manualmente valores no ficheiro do chat sem usar o [Atualizador de chat](#atualizador-de-chat).

**Formato da marca de tempo** (só texto): Muda o formato das marcas de tempo na transferência em texto. As opções são `UTC`, `Relativo` ao início do vídeo e `Nenhum`.

**Cortar**: Define a hora de início e de fim para cortar a transferência do chat, no formato \[horas\] \[minutos\] \[segundos\]. Cortar o chat torna a transferência mais pequena.

**Incorporar imagens** (só JSON e HTML): Transfere os emotes e emblemas do streamer e guarda-os dentro do chat transferido. O ficheiro fica muito maior.

**Emotes de terceiros** (só JSON e HTML): Transfere também os emotes dos serviços de terceiros indicados e guarda-os dentro do chat. Se o streamer não estiver registado num desses serviços, esse serviço é ignorado.

**Threads de transferência**: O número de threads de transferência em paralelo a usar. Com algumas ligações à internet, os servidores da Twitch podem recusar mais do que 1 thread de transferência de chat.

**Transferir**: Inicia a tarefa de transferência. Se, em vez disso, abrires o menu da seta, podes enviá-la para a [Fila de tarefas](#fila-de-tarefas) com a opção *Adicionar à fila*. As opções de transferência atuais são usadas nos dois casos.

### Atualizador de chat

Atualiza os emotes, emblemas, bits e o corte incorporados num chat transferido em JSON e/ou converte um chat JSON para outro formato.

![Figura 4.1](Images/chatupdateExample.png)
<br><sup>*Figura 4.1*</sup>

Para começar, clica no botão **Procurar** e escolhe um chat JSON transferido anteriormente. A partir daí, as opções de atualização ficam disponíveis e podes personalizar a tarefa. Se o vídeo de origem do chat ainda existir, as informações dele são carregadas na área de informação.

**Formato de transferência**: O formato do ficheiro em que o chat atualizado é guardado.

- `JSON` gera uma versão completa do chat, que pode ser usada para atualizar e renderizar.
- `Text` gera uma versão em texto simples do chat, ideal para ler enquanto vês um VOD.
- `HTML` gera uma página web local que imita o aspeto do site da Twitch.

**Compressão** (só JSON): Comprime o JSON gerado com o padrão de compressão GZip, o que reduz o tamanho do ficheiro em 40-90%. Não é recomendado se quiseres editar manualmente valores no ficheiro do chat sem usar o [Atualizador de chat](#atualizador-de-chat).

**Formato da marca de tempo** (só texto): Muda o formato das marcas de tempo no chat em texto. As opções são `UTC`, `Relativo` ao início do vídeo e `Nenhum`.

**Cortar**: Define a hora de início e de fim para cortar o chat atualizado, no formato \[horas\] \[minutos\] \[segundos\]. Se alargares o corte de um chat, o atualizador tenta obter os comentários que não estavam incluídos na transferência original. Se reduzires o corte de um chat, não é removido nenhum comentário.

**Incorporar em falta** (só JSON e HTML): Transfere os emotes ou emblemas que não estavam incluídos no chat JSON de entrada. Os emotes ou emblemas que já existem NÃO são substituídos.

**Substituir incorporados** (só JSON e HTML): Descarta todos os emotes e emblemas do chat JSON de entrada e transfere os emotes e emblemas atuais.

**Emotes de terceiros** (só JSON e HTML): Transfere também os emotes dos serviços de terceiros indicados e guarda-os dentro do chat. Se o streamer não estiver registado num desses serviços, esse serviço é ignorado.

**Atualizar**: Inicia a tarefa de atualização. Se, em vez disso, abrires o menu da seta, podes enviá-la para a [Fila de tarefas](#fila-de-tarefas) com a opção *Adicionar à fila*. As opções de atualização atuais são usadas nos dois casos.

### Renderização de chat

Renderiza um chat JSON como vídeo.

![Figura 5.1](Images/chatrender1Example.png)
<br><sup>*Figura 5.1*</sup>

![Figura 5.2](Images/chatrender2Example.png)
<br><sup>*Figura 5.2*</sup>

![Figura 5.3](Images/chatrender3Example.png)
<br><sup>*Figura 5.3*</sup>

![Figura 5.4](Images/chatrender4Example.png)
<br><sup>*Figura 5.4*</sup>

![Figura 5.5](Images/chatrender5Example.png)
<br><sup>*Figura 5.5*</sup>

![Figura 5.6](Images/rangeExample.png)
<br><sup>*Figura 5.6*</sup>

Para começar, clica no botão **Procurar** e escolhe um chat JSON transferido anteriormente. A partir daí, podes alterar as opções de renderização para personalizar a tarefa.

**Renderizar**: Inicia a tarefa de renderização. Se, em vez disso, abrires o menu da seta, podes enviá-la para a [Fila de tarefas](#fila-de-tarefas) com a opção *Adicionar à fila*. Também podes
escolher a opção *Renderização parcial* para renderizar só uma parte do chat (ver a figura 5.6). As opções de renderização atuais são usadas em todos os casos.

#### <ins>Geral</ins>

**Largura**: A largura da renderização do chat. Tem de ser um número par.

**Altura**: A altura da renderização do chat. Tem de ser um número par.

**Tipo de letra**: O tipo de letra usado na renderização do chat. O site da Twitch usa o *Inter*, que vem incluído no TwitchDownloader como *Inter Embedded*.

**Tamanho do tipo de letra**: O tamanho do tipo de letra.

**Cor do tipo de letra**: A cor do texto das mensagens.

**Cor de fundo**: A cor de fundo da renderização do chat.

**Cor de fundo alternativa**: A cor de fundo alternativa das mensagens. É preciso ativar *Fundos alternados*.

#### <ins>Renderização</ins>

**Contorno**: Acrescenta um contorno preto fino aos nomes de utilizador e às mensagens.

**Marcas de tempo**: Mostra, ao lado das mensagens do chat, uma marca de tempo relativa ao início do vídeo.

**Mensagens de subscrição**: Mostra as mensagens de subscrição, de renovação de subscrição e de subscrições oferecidas. Se estiver desativado, estas mensagens são excluídas da renderização.

**Emblemas do chat**: Mostra os emblemas do chat ao lado dos nomes de utilizador.

**Taxa de atualização**: O tempo, em segundos, entre cada novo grupo de comentários desenhado. Valores mais baixos tornam o chat mais fácil de acompanhar, mas aumentam ligeiramente o tempo de renderização.

**Dispersão**: Em novembro de 2022, uma alteração na API da Twitch fez com que as mensagens do chat passassem a ser transferidas apenas em segundos inteiros. Esta opção usa metadados adicionais para tentar repor as mensagens no momento em que foram realmente enviadas. Isto pode resultar numa ordem de comentários diferente. Para ter efeito, a taxa de atualização tem de ser inferior a 1.0.

**Fundos alternados**: Alterna a cor de fundo das mensagens do chat, uma sim, uma não, para ajudar a distingui-las.

**Melhorar a legibilidade dos nomes de utilizador**: Aumenta o contraste entre os nomes de utilizador e o fundo, à semelhança da opção _Readable Colors_ do chat da Twitch. Se os contornos estiverem ativados, esta opção aumenta o contraste dos nomes de utilizador em relação ao contorno, em vez do fundo.

**Emotes do BTTV**: Ativa os emotes do BTTV na renderização.

**Emotes do FFZ**: Ativa os emotes do FFZ na renderização.

**Emotes do 7TV**: Ativa os emotes do 7TV na renderização.

**Offline**: Renderiza sem fazer nenhum pedido à rede, usando apenas a informação e as imagens incorporadas no chat JSON.

**Avatares dos utilizadores**: Ativa os avatares dos utilizadores na renderização.

**Filtro de emblemas do chat**: Não renderiza os emblemas indicados. Por exemplo, na figura 5.2, os emblemas *Sem áudio* ou *Sem vídeo* nunca são renderizados.

**Lista de utilizadores ignorados**: Uma lista de utilizadores, separados por vírgulas e sem distinguir maiúsculas de minúsculas, que são removidos da renderização. Por exemplo, na figura 5.2, o Streamlabs, o StreamElements e o Nightbot são removidos da renderização.

**Lista de palavras proibidas**: Uma lista de palavras, separadas por vírgulas e sem distinguir maiúsculas de minúsculas, que fazem com que as mensagens que as contêm sejam removidas da renderização. Por exemplo, na figura 5.2, qualquer mensagem que contenha `" pog "`, `"[pOg+"` ou `"/POg9"` é removida da renderização. Uma mensagem que contenha `" poggers "` não é removida.

**Fornecedor de emojis**: O estilo dos emojis usados na renderização. Neste momento são suportados os emojis _Twemoji_ do Twitter, _Noto Color_ da Google e os do teu sistema (_Nenhum_).

#### <ins>Escala</ins>

**Escala dos emotes**: A escala dos emotes.

**Escala dos emblemas**: A escala dos emblemas.

**Escala dos emojis**: A escala dos emojis.

**Escala dos avatares**: A escala dos avatares.

**Escala do contorno**: A espessura dos contornos da renderização.

**Escala do espaçamento vertical**: A escala do espaço entre mensagens.

**Escala da margem lateral**: A escala da margem horizontal.

**Escala da altura das secções**: A escala de uma linha de texto.

**Escala do espaçamento entre palavras**: A escala do espaço entre palavras.

**Escala do espaçamento dos emotes**: A escala do espaço entre emotes e outros emotes ou palavras.

**Escala do traço do destaque**: A escala da largura da barra lateral das mensagens destacadas/de subscrição.

**Escala do recuo do destaque**: A escala do recuo das mensagens destacadas/de subscrição.

#### <ins>Codificação</ins>

**Formato do ficheiro**: O formato do ficheiro da renderização.

**Codec**: O codec usado na renderização.

**Fotogramas por segundo**: O número de fotogramas por segundo da renderização.

**Gerar máscara**: Gera um segundo ficheiro com uma máscara a preto e branco do texto e das imagens da renderização. O canal alfa da cor de fundo TEM de ser inferior a 255.

**Nitidez**: Aplica um filtro de nitidez ao vídeo renderizado. Aumenta ligeiramente o tempo de renderização e o tamanho do ficheiro. Funciona melhor com um _Tamanho do tipo de letra_ de 24 ou mais.

#### <ins>FFmpeg</ins>

**Aviso: alterar os argumentos do FFmpeg pode causar erros de pipe!**

**Argumentos de entrada**: Os argumentos que controlam a entrada renderizada enviada para o FFmpeg.

**Argumentos de saída**: Os argumentos que controlam a saída codificada pelo FFmpeg.

**Repor predefinições**: Repõe os dois argumentos do FFmpeg nos valores predefinidos.

#### <ins>Otimizar a velocidade de renderização</ins>

Se a renderização te parecer demasiado lenta, experimenta uma destas opções:

| Grande impacto                        | Impacto médio                         | Pouco impacto                                              |
|---------------------------------------|---------------------------------------|------------------------------------------------------------|
| Reduzir a largura da renderização     | Desativar os emotes do BTTV, FFZ, 7TV | Desativar a dispersão se a taxa de atualização for <1.0   |
| Reduzir a altura da renderização      | Aumentar a taxa de atualização        | Desativar as mensagens de subscrição                       |
| Reduzir os fotogramas por segundo     | Mudar para os emojis do sistema       | Desativar os contornos                                     |
| Desativar a geração de máscara        |                                       | Desativar os fundos alternados                             |
| Desativar a nitidez da imagem         |                                       | Desativar os avatares dos utilizadores                     |
| Mudar o codec para H.264              |                                       |                                                            |

### Fila de tarefas

Cria e gere várias tarefas.

![Figura 6.1](Images/taskqueueExample.png)
<br><sup>*Figura 6.1*</sup>

![Figura 6.2](Images/massurlExample.png)
<br><sup>*Figura 6.2*</sup>

![Figura 6.3](Images/massvodExample.png)
<br><sup>*Figura 6.3*</sup>

![Figura 6.4](Images/massclipExample.png)
<br><sup>*Figura 6.4*</sup>

![Figura 6.5](Images/enqueueExample.png)
<br><sup>*Figura 6.5*</sup>

A Fila de tarefas permite correr muitas tarefas, umas a seguir às outras ou em paralelo. Qualquer tarefa das outras 5 páginas pode ser enviada para a Fila de tarefas com o respetivo botão *Adicionar à fila* (ver a figura 6.5).

Na página da Fila de tarefas há 4 limites:

**Transferências de VODs**: O número de transferências de VODs/destaques que podem decorrer em simultâneo.

**Transferências de clips**: O número de transferências de clips que podem decorrer em simultâneo.

**Transferências de chat**: O número de transferências/atualizações de chat que podem decorrer em simultâneo.

**Renderizações de chat**: O número de renderizações de chat que podem decorrer em simultâneo.

A Fila de tarefas tem também 3 tipos de transferência em massa:

**Lista de URLs**: Uma lista de URLs de VODs, destaques ou clips, que são todos processados com as mesmas opções da fila. Ver a figura 6.2 e a figura 6.5.

**Procurar VODs**: Uma janela para procurar todos os VODs de um streamer, que são todos processados com as mesmas opções da fila. Ver a figura 6.3 e a figura 6.5.

**Procurar clips**: Uma janela para procurar todos os clips de um streamer, que são todos processados com as mesmas opções da fila. Ver a figura 6.3 e a figura 6.5.

### Definições

Gere o comportamento da aplicação.

![Figura 7.1](Images/settingsExample.png)
<br><sup>*Figura 7.1*</sup>

**Pasta da cache**: A pasta onde são guardados os ficheiros de trabalho temporários. Inclui as transferências de VODs, os emotes, os emblemas e os cheermotes.

- **Limpar**: Elimina todos os ficheiros da cache do TwitchDownloader. Não é recomendado, a não ser que a aplicação não esteja a funcionar corretamente.
- **Procurar**: Escolhe uma nova pasta para a cache temporária. Os ficheiros da cache que já existem não são movidos.

**Ocultar botão de doação**: Oculta o botão de doação.

**Formato da hora**: Define como a hora é apresentada na interface e nos modelos de nome de ficheiro.

**Erros detalhados**: Mostra janelas com a descrição do erro quando ocorre um erro.

**Tema**: O tema da aplicação. Consulta [Temas](#temas) para mais detalhes.

**Idioma**: O idioma da aplicação. Consulta [Tradução](#tradução) para mais detalhes.

**Largura de banda máxima por thread**: A largura de banda máxima que as novas threads de transferência podem usar, em kibibytes por segundo (KiB/s).

**Níveis de registo**: Ativa diferentes níveis de registo, para facilitar a depuração.

**Modelos de nome de ficheiro das transferências**: Os modelos usados para gerar os nomes de ficheiro predefinidos das transferências.

**Repor predefinições**: Repõe o valor predefinido de todas as definições, incluindo as opções memorizadas em cada página. É preciso reiniciar a aplicação para as alterações terem efeito.

**Guardar**: Guarda as alterações feitas na janela de definições e fecha a janela.

**Cancelar**: Descarta as alterações feitas na janela de definições e fecha a janela.

## Resolução de problemas

### Problemas que não são erros

Alguns problemas não são considerados erros. Estes devem ser reportados como uma [issue no GitHub](https://github.com/lay295/TwitchDownloader/issues), com os valores usados que causaram o problema. Alguns exemplos de problemas que não são erros:

- A transferência de um vídeo fica parada em `A transferir: 99%` durante mais de 5 minutos
- O estado da renderização de um chat não é atualizado durante mais de 10 segundos
- Faltam comentários na renderização de um chat
- Um elemento da interface não muda quando se altera o tema da aplicação
- Alterar uma opção, como incorporar emotes, não tem efeito

### Erros comuns

Um erro pode ser considerado "comum" se acontecer antes de iniciar uma tarefa ou logo a seguir ao início de uma tarefa. Um erro comum tem também uma mensagem de erro clara, às vezes acompanhada de uma janela, a explicar o que correu mal. Alguns exemplos de erros comuns:

- Não foi possível encontrar a miniatura
  - O VOD expirou ou está em direto neste momento
- Não foi possível obter as informações do vídeo/clip
  - O VOD/clip indicado é inválido, foi removido, ou é privado/exclusivo para subscritores e não foi indicado um OAuth válido
- Não foi possível interpretar os valores introduzidos
  - Um ou mais valores da renderização são inválidos; consulta o registo

### Erros invulgares

Um erro invulgar reconhece-se por uma janela com o título "Erro fatal" ou por uma mensagem de erro pouco clara. Estes devem ser reportados como uma [issue no GitHub](https://github.com/lay295/TwitchDownloader/issues), com os valores usados que causaram o erro. Alguns exemplos de erros invulgares:

- Error converting value 'XXX' to type 'XXX'. Path 'XXX', line #, position #.
- Cannot access child value on Newtonsoft.Json.Linq.JValue.
- Response status code does not indicate success: 404 (Not Found).
- The pipe has been ended.
  - Ocorreu um problema com o FFmpeg. Repõe os argumentos predefinidos e tenta novamente. Se continuar sem funcionar, cria uma nova issue no GitHub.

Para nos ajudares a encontrar a origem de um erro, ativa `Erros detalhados` nas [definições](#definições) e faz uma captura de ecrã da janela que aparece, com o título "Saída de erros detalhada".

## Tradução

A aplicação WPF está disponível em vários idiomas graças a membros generosos da comunidade que se ofereceram para a traduzir.

Se te sentes capaz de fazer uma tradução e o TwitchDownloaderWPF não está disponível na tua língua materna, ou a tradução para a tua língua está incompleta, a tua ajuda é bem-vinda!

Se precisares de ajuda para começar, vê o commit [53245be1fe55768d525905e81cc2cd0c12469b03](https://github.com/lay295/TwitchDownloader/commit/53245be1fe55768d525905e81cc2cd0c12469b03), consulta o [AvailableCultures.cs](Services/AvailableCultures.cs), lê a [discussão original sobre a tradução](https://github.com/lay295/TwitchDownloader/issues/445) ou cria uma [issue](https://github.com/lay295/TwitchDownloader/issues/new/choose) a pedir ajuda.

Se não tiveres a certeza de como traduzir um texto ou parte de um texto, podes deixá-lo em inglês.

## Temas

A aplicação inclui um tema claro e um tema escuro, com a opção de mudar automaticamente entre os 2 de acordo com o tema atual das aplicações do Windows. Neste momento, os temas claro e escuro são substituídos sempre que a aplicação é aberta, para estarem sempre atualizados.

Para começares a criar o teu próprio tema, basta duplicares um dos temas incluídos e abri-lo no teu editor de texto preferido.

A aplicação WPF usa alguns elementos de um pacote chamado _HandyControl_, que não suportam totalmente temas. A maioria dos elementos do HandyControl só permite mudar a cor do texto e dos contornos, o que significa que os fundos têm de ser brancos ou escuros. Para controlar isto, define a chave booleana `DarkHandyControl` como true ou false.

Para ativar barras de título escuras no teu tema, define a chave booleana `DarkTitleBar` como true.

As restantes chaves `SolidColorBrush` controlam as cores da aplicação e dos seus elementos, como o fundo da aplicação, o texto e as cores dos contornos. As chaves 'Inner' servem para dar profundidade a elementos dentro de outros elementos, como se vê no diagrama seguinte:

```
/---------------------------[-][#][x]
|           AppBackground           |
| /-------------------------------\ |
| |     AppElementBackground      | |
| | /---------------------------\ | |
| | | AppInnerElementBackground | | |
| | |                           | | |
| | \---------------------------/ | |
| |                               | |
| \-------------------------------/ |
|                                   |
\-----------------------------------/
```

Neste caso, o `AppElementBackground` é usado por uma moldura, enquanto o `AppInnerElementBackground` é usado por uma etiqueta com contorno, pelo fundo de uma imagem vazia ou por algo semelhante.

**Notas importantes**

- O `Dark.xaml` e o `Light.xaml` são sempre substituídos quando a aplicação é aberta.
- Os nomes dos ficheiros são lidos sem distinguir maiúsculas de minúsculas, ou seja, `Dark.xaml` e `dark.xaml` não podem ser diferenciados.
- Não te esqueças de editar o comentário do autor no topo do ficheiro do tema!
- O teu tema pode ser incluído no programa! Carrega-o no teu fork do TwitchDownloader e [cria um pull request](https://github.com/lay295/TwitchDownloader/pulls).

Para instruções offline sobre como criar temas personalizados, consulta o [`Themes/README.txt`](Themes/README.txt), que é gerado de novo sempre que a aplicação é aberta.
