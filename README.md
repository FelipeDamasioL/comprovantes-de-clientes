# Comprovantes de clientes

Aplicativo para Windows 10 que cadastra clientes, gera códigos de identificação e imprime duas vias em uma folha A4. Versão 0.7. Feito com Windows Forms e .NET Framework 4.x; funciona sem internet.

## Instalação

Baixe `Instalar-Comprovantes.exe` na seção **Releases**, abra o arquivo e clique em **Instalar e abrir**. Não é necessário ter permissões de administrador.

## Compilar

No Windows, abra o Prompt do Desenvolvedor do Visual Studio para .NET Framework e execute na pasta do projeto:

```bat
csc /nologo /target:winexe /out:ComprovantesCliente.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Xml.dll Comprovantes.cs
csc /nologo /target:winexe /out:Instalar-Comprovantes.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /resource:ComprovantesCliente.exe,ComprovantesCliente.exe Setup.cs
```

## Dados

O histórico fica localmente em `%LOCALAPPDATA%\ComprovantesCliente\historico.xml`. Os cadastros contêm dados de clientes. Mantenha esse arquivo fora do repositório e faça cópias de segurança com cuidado.

Veja [Como-usar.txt](Como-usar.txt) para instruções completas.

