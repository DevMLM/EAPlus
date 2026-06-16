using EAPlus.Client.Network;
using EAPlus.Shared.Protocol;
using EAPlus.Shared.Protocol.Payloads;

namespace EAPlus.Client.Forms;

public class LoginForm : Form
{
    private readonly TextBox _txtEmail = new();
    private readonly TextBox _txtSenha = new();

    public LoginForm()
    {
        Text = "EAPlus — Login";
        Width = 430; Height = 320;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;

        var titulo = new Label
        {
            Text = "Sistema de Gerenciamento de Eventos",
            Left = 20, Top = 15, Width = 380,
            Font = new Font("Segoe UI", 12, FontStyle.Bold)
        };

        // ---- Usuário ----
        var grpUser = new GroupBox { Text = "Entrar como Usuário", Left = 20, Top = 55, Width = 380, Height = 95 };
        var lblEmail = new Label { Text = "E-mail:", Left = 15, Top = 32, Width = 55 };
        _txtEmail.Left = 75; _txtEmail.Top = 29; _txtEmail.Width = 285;
        var btnUser = new Button { Text = "Entrar", Left = 75, Top = 58, Width = 120 };
        btnUser.Click += (s, e) => EntrarUsuario();
        grpUser.Controls.AddRange(new Control[] { lblEmail, _txtEmail, btnUser });

        // ---- Admin ----
        var grpAdmin = new GroupBox { Text = "Entrar como Administrador", Left = 20, Top = 160, Width = 380, Height = 95 };
        var lblSenha = new Label { Text = "Senha:", Left = 15, Top = 32, Width = 55 };
        _txtSenha.Left = 75; _txtSenha.Top = 29; _txtSenha.Width = 285; _txtSenha.UseSystemPasswordChar = true;
        var btnAdmin = new Button { Text = "Entrar", Left = 75, Top = 58, Width = 120 };
        btnAdmin.Click += (s, e) => EntrarAdmin();
        grpAdmin.Controls.AddRange(new Control[] { lblSenha, _txtSenha, btnAdmin });

        Controls.AddRange(new Control[] { titulo, grpUser, grpAdmin });
    }

    private void EntrarUsuario()
    {
        var email = _txtEmail.Text.Trim();
        if (!email.Contains('@'))
        {
            MessageBox.Show("Informe um e-mail válido.", "Atenção");
            return;
        }
        AbrirPrincipal(admin: false, email: email);
    }

    private void EntrarAdmin()
    {
        var resp = ClienteTcp.Enviar(Command.LoginAdmin, new LoginAdminPayload { Senha = _txtSenha.Text });
        if (resp.Status != ResponseStatus.Ok)
        {
            MessageBox.Show(resp.Message, "Login");
            return;
        }
        AbrirPrincipal(admin: true, email: "admin");
    }

    private void AbrirPrincipal(bool admin, string email)
    {
        Hide();
        using (var main = new MainForm(admin, email))
            main.ShowDialog();
        Close();
    }
}
