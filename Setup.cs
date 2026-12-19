using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]

public static class Setup {
    [STAThread] public static int Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var form = new Form { Text = "Instalar Comprovantes de clientes", ClientSize = new Size(540, 290), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, StartPosition = FormStartPosition.CenterScreen, Font = new Font("Segoe UI", 10) };
        form.Controls.Add(new Label { Text = "Comprovantes de clientes", Font = new Font("Segoe UI", 20, FontStyle.Bold), Location = new Point(24, 24), AutoSize = true });
        form.Controls.Add(new Label { Text = "Cadastro rápido e impressão de duas vias em A4.\n\nInstalação para este usuário, sem precisar de administrador.\nUm atalho será criado na área de trabalho e no menu Iniciar.", Location = new Point(26, 80), Size = new Size(490, 110) });
        var button = new Button { Text = "Instalar e abrir", Location = new Point(325, 220), Size = new Size(180, 42) };
        form.Controls.Add(button);
        button.Click += delegate {
            button.Enabled = false;
            try {
                if (Process.GetProcessesByName("ComprovantesCliente").Length > 0) throw new Exception("Feche o programa Comprovantes de clientes antes de instalar novamente.");
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "ComprovantesCliente");
                Directory.CreateDirectory(folder);
                string exe = Path.Combine(folder, "ComprovantesCliente.exe");
                using (Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("ComprovantesCliente.exe"))
                using (var file = File.Create(exe)) resource.CopyTo(file);
                string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Comprovantes de clientes.lnk");
                string start = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Comprovantes de clientes.lnk");
                Shortcut(desktop, exe, folder); Shortcut(start, exe, folder);
                string uninstall = Path.Combine(folder, "Desinstalar.ps1");
                string script = @"Add-Type -AssemblyName System.Windows.Forms
if ([System.Windows.Forms.MessageBox]::Show('Desinstalar o programa? O histórico de clientes será mantido.', 'Comprovantes', 'YesNo', 'Question') -ne 'Yes') { exit }
if (Get-Process -Name ComprovantesCliente -ErrorAction SilentlyContinue) { [System.Windows.Forms.MessageBox]::Show('Feche o programa e tente novamente.'); exit }
$installDir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\ComprovantesCliente'
$expectedDir = [IO.Path]::GetFullPath($installDir)
if ([IO.Path]::GetFullPath($PSScriptRoot) -ne $expectedDir) { throw 'Diretório de instalação inválido.' }
$links = @((Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Comprovantes de clientes.lnk'), (Join-Path ([Environment]::GetFolderPath('Programs')) 'Comprovantes de clientes.lnk'))
foreach ($link in $links) { if (Test-Path -LiteralPath $link) { Remove-Item -LiteralPath $link -Force } }
Remove-Item -LiteralPath (Join-Path $installDir 'ComprovantesCliente.exe') -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\ComprovantesCliente' -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $PSCommandPath -Force
if (@(Get-ChildItem -LiteralPath $installDir -Force).Count -eq 0) { Remove-Item -LiteralPath $installDir }
[System.Windows.Forms.MessageBox]::Show('Programa desinstalado. O histórico de clientes foi mantido.', 'Comprovantes')
";
                File.WriteAllText(uninstall, script, new UTF8Encoding(true));
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ComprovantesCliente")) {
                    key.SetValue("DisplayName", "Comprovantes de clientes"); key.SetValue("DisplayVersion", "1.3.0");
                    key.SetValue("InstallLocation", folder); key.SetValue("DisplayIcon", exe);
                    string powershell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
                    key.SetValue("UninstallString", "\"" + powershell + "\" -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \"" + uninstall + "\"");
                    key.SetValue("NoModify", 1); key.SetValue("NoRepair", 1);
                }
                Process.Start(exe); form.Close();
            } catch (Exception e) { MessageBox.Show(form, "Não foi possível instalar.\n" + e.Message, "Instalação", MessageBoxButtons.OK, MessageBoxIcon.Error); button.Enabled = true; }
        };
        Application.Run(form); return 0;
    }
    static void Shortcut(string path, string exe, string folder) {
        Type type = Type.GetTypeFromProgID("WScript.Shell"); object shell = Activator.CreateInstance(type);
        object link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
        Type lt = link.GetType();
        lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { exe });
        lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { folder });
        lt.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { "Imprimir duas vias de identificação do cliente em A4" });
        lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        System.Runtime.InteropServices.Marshal.ReleaseComObject(link); System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
    }
}
