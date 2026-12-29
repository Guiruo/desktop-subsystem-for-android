# Solução de problemas e logs

[English](../troubleshooting.md) · [한국어](../ko/troubleshooting.md) · [日本語](../ja/troubleshooting.md) · [简体中文](../zh-CN/troubleshooting.md) · [繁體中文](../zh-TW/troubleshooting.md) · [Español](../es/troubleshooting.md) · [Français](../fr/troubleshooting.md) · [Deutsch](../de/troubleshooting.md) · **Português (Brasil)** · [Русский](../ru/troubleshooting.md) · [Italiano](../it/troubleshooting.md) · [Tiếng Việt](../vi/troubleshooting.md) · [Bahasa Indonesia](../id/troubleshooting.md) · [Türkçe](../tr/troubleshooting.md)

Esta página ajuda você a descobrir por que o Pixel for Windows (Pixel) não funciona,
a ler o log do Android e a enviar um relato de problema. Ela cobre o Windows e, onde indicado, o
Linux.

## Verifique o estado primeiro

```
pixel status          # estado do Android, problemas e atualização pendente, se houver
pixel start --wait    # inicia o Android e espera até ele inicializar
```

A página **General** (geral) das Pixel Settings mostra o mesmo estado.

| `pixel status` | Pixel Settings | Significado |
|---|---|---|
| `Active` | **Running** | O Android inicializou, e o agente do Pixel dentro dele está conectado |
| `Dozing` | **Dozing (idle)** | O Android está ocioso. Veja [Memória](memory.md) |
| `Frozen` | **Frozen** | O Android está congelado até você abrir uma das janelas dele |
| `Stalled` | **Not ready** | O Android está rodando, mas demorou demais. A linha seguinte diz por quê e o que fazer |

## Problemas comuns

| Problema | O que fazer |
|---|---|
| A instalação diz que a Plataforma de Máquina Virtual está desativada | Ative o recurso do Windows, reinicie e execute a instalação de novo. Veja [Primeiros passos](getting-started.md) |
| Nenhuma janela de app abre | Saia da sua conta e entre de novo. O gerenciador de janelas inicia quando você entra |
| Um app abre em um tamanho ruim | `pixel app-window <package> reset` |
| O Android não inicializa depois de uma atualização de imagem | Nada. O Pixel volta sozinho para a imagem anterior, e `pixel status` informa isso |
| O Android não tem rede | Abra a página **Network** das Pixel Settings, ou execute `pixel network`. Ela mostra o modo, o endereço, os servidores DNS e qualquer problema |
| O Android está com defeito e nada mais ajuda | Redefina os dados do Android (abaixo) |

### Redefinir os dados do Android

A redefinição apaga todos os apps que você instalou, as suas contas e todos os dados dos apps.
Depois, o Android inicia como na primeira instalação. A imagem do Android e as configurações do
Pixel permanecem.

- Nas Pixel Settings: página **Advanced** (avançado) > **Reset Android's data** > **Reset**.
- Na linha de comando: `pixel reset-data` informa o que seria perdido. `pixel reset-data --yes`
  apaga os dados.

## Ler o log do Android

O log do Android fica na memória, dentro do Android, e nunca é gravado em um arquivo. Ele só
chega ao seu PC enquanto algo o lê.

- Nas Pixel Settings: a página **Logs**. Você pode filtrar por tag ou texto, e pausar.
- Na linha de comando:

  ```
  pixel logcat                        # acompanha o log; Ctrl+C encerra
  pixel logcat -d -b all *:W          # o que o log contém agora, avisos e acima
  pixel logcat ActivityManager:I *:S  # só uma tag
  ```

## Enviar um relato de problema

1. Salve os diagnósticos. Na página **Logs**, selecione **Save diagnostics** (salvar
   diagnósticos), ou execute:

   ```
   pixel logs collect -o diag.zip
   ```

   Isso leva um minuto ou mais.
2. Anexe o arquivo zip a uma
   [issue](https://github.com/Guiruo/desktop-subsystem-for-android/issues).

O arquivo contém todo o log do Android, os registros de falhas dele (tombstones, rastreamentos
de ANR, dropbox, pstore), um resumo dos serviços de sistema do Android e os logs do Pixel neste PC
que dizem respeito a você, sem as linhas de outros usuários. O `summary.txt` no arquivo informa
o que não pôde ser coletado.

## Onde ficam os logs no Windows

| Pasta | Arquivos |
|---|---|
| `%LOCALAPPDATA%\Pixel\logs\` | `pixel-wm.log` (o gerenciador de janelas), `pixel-app-window.log` (as janelas dos apps) |
| `%ProgramData%\Pixel\logs\` | `pixel-hostd.log` (o serviço), `android-<SID>.log` (o console do Android de cada usuário, no máximo 2 MiB por inicialização), `setup-<version>.log` (as autoatualizações) |

Para abri-los, use **Open my log folder** e **Open the service's log folder (administrators)**
na página **Advanced** das Pixel Settings.

## Onde ficam os logs no Linux (ainda não lançado)

Os serviços gravam no journal do systemd:

```
journalctl -u pixel-hostd
journalctl --user -u pixel-devices -u pixel-compositor
```

## Todos os comandos

`pixel` sem argumentos mostra todos os comandos. Acrescente `--json` para ter uma saída que
programas consigam ler.

---

Android é uma marca registrada da Google LLC. Windows é uma marca registrada do grupo de
empresas Microsoft. O Pixel não é afiliado ao Google nem à Microsoft, nem endossado ou patrocinado
por eles.
