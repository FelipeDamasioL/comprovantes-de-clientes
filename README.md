# Comprovantes de clientes

Aplicativo desktop para Windows que cadastra clientes, gera códigos de identificação e imprime duas vias em uma folha A4. Versão 1.3, feita com Windows Forms e .NET Framework 4.x. Funciona sem internet.

## Compilar

No Windows, abra o Prompt do Desenvolvedor do Visual Studio para .NET Framework e execute na pasta do projeto:

```bat
csc /nologo /target:winexe /out:ComprovantesCliente.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Xml.dll Comprovantes.cs
csc /nologo /target:winexe /out:Instalar-Comprovantes.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /resource:ComprovantesCliente.exe,ComprovantesCliente.exe Setup.cs
```

O primeiro comando compila o aplicativo. O segundo incorpora o executável ao instalador. Os binários gerados ficam fora do controle de versão.

## Dados

O histórico fica localmente em `%LOCALAPPDATA%\ComprovantesCliente\historico.xml`. Os cadastros contêm dados de clientes; mantenha esse arquivo fora do repositório e faça cópias de segurança com cuidado.

Veja [Como-usar.txt](Como-usar.txt) para instruções de instalação, operação e restauração do histórico.
