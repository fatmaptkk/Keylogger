using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Windows.Forms;
// test
namespace Keylogger
{
    public partial class Form1 : Form
    {
        private readonly StringBuilder _buffer = new StringBuilder();
        private bool _logging = false;

        // DİKKAT: Sadece demo/video için. GitHub'a şifre bırakma!
        private const string EMAIL_FROM = "fatmaptkk@gmail.com";          
        private const string EMAIL_APP_PASSWORD = "eaecrmrjzsvtfszm"; 
        private const string EMAIL_TO = "fatmaptkk@gmail.com";                                   

        public Form1()
        {
            InitializeComponent();

            // Form temel ayarları
            this.KeyPreview = true;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "Klavye Olayları Demo";

            // Genel olaylar
            this.Load += Form1_Load;
            this.Resize += Form1_Resize;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Üst butonlar
            btnStart.Click += btnStart_Click;
            btnStop.Click += btnStop_Click;
            btnSave.Click += btnSave_Click;               // pnlSave göster
            btnSendEmail.Click += btnSendEmail_Click;     // direkt gönder (panel açmaz)

            // Panel içi butonlar
            btnDoSave.Click += btnDoSave_Click;
            // btnDoSend artık kullanılmıyor; pnlEmail gizli

            // txtLog varsayılanları
            txtLog.ReadOnly = true;
            txtLog.Multiline = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.WordWrap = true;
            if (txtLog.Font.Size < 10f)
                txtLog.Font = new Font(txtLog.Font.FontFamily, 11f);

            
            // Başlangıç görünümü
            UpdateStatus("Hazır");
            TogglePanels(false, false);
            LayoutHeader();
        }

        // Düzen/yerleşim
        private void LayoutHeader()
        {
            int x = 8, y = 12, gap = 8;

            // Varsayılan boyutlar (gerekirse)
            if (btnStart.Width == 0) btnStart.Size = new Size(110, 34);
            if (btnStop.Width == 0) btnStop.Size = new Size(110, 34);
            if (btnSave.Width == 0) btnSave.Size = new Size(130, 34);
            if (btnSendEmail.Width == 0) btnSendEmail.Size = new Size(140, 34);

            btnStart.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnStop.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnSave.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnSendEmail.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            btnStart.Location = new Point(x, y); x += btnStart.Width + gap;
            btnStop.Location = new Point(x, y); x += btnStop.Width + gap;
            btnSave.Location = new Point(x, y); x += btnSave.Width + gap;
            btnSendEmail.Location = new Point(x, y);

            // Durum etiketi sağa
            lblStatus.AutoSize = true;
            lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            int rightPad = 14;
            lblStatus.Location = new Point(
                Math.Max(8, pnlTop.Width - lblStatus.Width - rightPad),
                y + 4
            );

            // Kutucuk paneller (butonların altı, sağa yaslı)
            int panelTop = pnlTop.Bottom + 6;
            int panelWidth = 360;

            pnlSave.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            if (pnlSave.Width == 0) pnlSave.Size = new Size(panelWidth, 130);
            pnlSave.Location = new Point(Math.Max(8, this.ClientSize.Width - panelWidth - rightPad), panelTop);

            
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            LayoutHeader();
        }

        private void UpdateStatus(string msg)
        {
            lblStatus.Text = "Durum: " + msg;
        }

        private void TogglePanels(bool showSave, bool showEmail)
        {
            pnlSave.Visible = showSave;
            // pnlEmail her zaman gizli kalacak
            
        }

        // Başlat/Durdur
        private void btnStart_Click(object sender, EventArgs e)
        {
            if (_logging) return;
            _logging = true;

            this.KeyDown += Form1_KeyDown;
            this.KeyPress += Form1_KeyPress;

            txtLog.AppendText(
                Environment.NewLine +
                $"[Kayıt Başladı] {DateTime.Now:yyyy-MM-dd HH:mm:ss}" +
                Environment.NewLine + Environment.NewLine
            );

            UpdateStatus("Açık");
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            if (!_logging) return;
            _logging = false;

            this.KeyDown -= Form1_KeyDown;
            this.KeyPress -= Form1_KeyPress;

            txtLog.AppendText(
                Environment.NewLine +
                $"[Kayıt Durduruldu] {DateTime.Now:yyyy-MM-dd HH:mm:ss}" +
                Environment.NewLine + Environment.NewLine
            );

            UpdateStatus("Hazır");
        }

        // Klavye yakalama: sadece normal karakterler + Enter/Tab/Space
        private void Form1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!_logging) return;
            char ch = e.KeyChar;
            _buffer.Append(ch);
            txtLog.AppendText(ch.ToString());
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (!_logging) return;

            string token = null;
            if (e.KeyCode == Keys.Enter) token = Environment.NewLine;
            else if (e.KeyCode == Keys.Tab) token = "\t";
            else if (e.KeyCode == Keys.Space) token = " ";

            if (token != null)
            {
                _buffer.Append(token);
                txtLog.AppendText(token);
            }
        }

        // Üst butonlar: panelleri aç veya direkt gönder
        private void btnSave_Click(object sender, EventArgs e)
        {
            TogglePanels(showSave: true, showEmail: false);
        }

        private void btnSendEmail_Click(object sender, EventArgs e)
        {
            // Direkt gönder (panel açmaz)
            QuickSendEmail();
        }

        // pnlSave: Kaydet
        private void btnDoSave_Click(object sender, EventArgs e)
        {
            string name = string.IsNullOrWhiteSpace(txtSaveName.Text)
                ? "typed_log.txt"
                : txtSaveName.Text.Trim();

            if (chkIncludeTime != null && chkIncludeTime.Checked)
            {
                string ext = Path.GetExtension(name);
                string fileNameOnly = Path.GetFileNameWithoutExtension(name);
                if (string.IsNullOrWhiteSpace(ext)) ext = ".txt";
                name = $"{fileNameOnly}_{DateTime.Now:yyyyMMdd_HHmmss}{ext}";
            }

            string folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string fullPath = Path.Combine(folder, name);

            File.WriteAllText(fullPath, _buffer.ToString(), Encoding.UTF8);
            MessageBox.Show("Kaydedildi: " + fullPath, "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            TogglePanels(false, false);
        }

        /* ================== Yardımcı Temizleyiciler ================== */

        // Metinden e‑posta adreslerini (local-part@domain) tamamen siler.
        private string RemoveEmails(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            var sb = new StringBuilder(input.Length);
            int i = 0;
            while (i < input.Length)
            {
                int at = input.IndexOf('@', i);
                if (at == -1)
                {
                    sb.Append(input, i, input.Length - i);
                    break;
                }

                // local-part başlangıcı (harf/rakam/._-)
                int start = at - 1;
                while (start >= i && (char.IsLetterOrDigit(input[start]) || input[start] == '.' || input[start] == '_' || input[start] == '-'))
                    start--;
                start++;

                // domain sonu (boşluk, kontrol, virgül, ;, ), () vs.)
                int end = at + 1;
                while (end < input.Length && !char.IsWhiteSpace(input[end]) && input[end] != ',' && input[end] != ';' && input[end] != ')' && input[end] != '(')
                    end++;

                // 'i' den 'start'a kadar olan güvenli kısmı ekle, e‑posta aralığını atla
                if (start > i) sb.Append(input, i, start - i);

                i = end; // e‑posta bloğunu tamamen sil
            }
            return sb.ToString();
        }

        // Köşeli parantezli belirteçleri ([...]) ve çıplak "BACKSPACE", "ESC", "F1" gibi token'ları siler.
        private string RemoveMarkers(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            var sb = new StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c == '[')
                {
                    int close = input.IndexOf(']', i + 1);
                    if (close != -1)
                    {
                        i = close; // aralığı atla
                        continue;
                    }
                }
                sb.Append(c);
            }

            string s = sb.ToString();

            string[] tokens = {
                "BACKSPACE","ESC","TAB","ENTER","SHIFT","CTRL","ALT",
                "CAPSLOCK","NUMLOCK","SCROLLLOCK",
                "INSERT","DELETE","HOME","END","PAGEUP","PAGEDOWN",
                "UP","DOWN","LEFT","RIGHT"
            };

            foreach (var t in tokens)
                s = s.Replace(t, "");

            for (int f = 1; f <= 24; f++)
                s = s.Replace("F" + f.ToString(), "");

            return s;
        }

        // Tek tıkla e‑posta gönder (sabit bilgilerle)
        private void QuickSendEmail()
        {
            string from = EMAIL_FROM.Trim();
            string appPass = EMAIL_APP_PASSWORD.Trim();
            string to = string.IsNullOrWhiteSpace(EMAIL_TO) ? from : EMAIL_TO.Trim();

            string tempPath = null;

            try
            {
                // İçeriği al, e‑postaları ve belirteçleri kaldır
                string all = _buffer.ToString();
                string cleaned = RemoveEmails(all);
                cleaned = RemoveMarkers(cleaned);

                string preview = cleaned.Length > 200 ? cleaned.Substring(0, 200) + "... [kısaltıldı]" : cleaned;
                string body = $"Toplam karakter: {cleaned.Length}{Environment.NewLine}{Environment.NewLine}Örnek içerik:{Environment.NewLine}{preview}";

                // Geçici .txt dosyası
                string tempFolder = Path.GetTempPath();
                string fileName = $"typed_log_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                tempPath = Path.Combine(tempFolder, fileName);
                File.WriteAllText(tempPath, cleaned, Encoding.UTF8);

                using (var mail = new MailMessage())
                {
                    mail.From = new MailAddress(from);
                    mail.To.Add(to);
                    mail.Subject = "Klavye Oturum Özeti - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    mail.Body = body;
                    mail.Attachments.Add(new Attachment(tempPath));

                    using (var smtp = new SmtpClient("smtp.gmail.com", 587))
                    {
                        smtp.EnableSsl = true;
                        smtp.Credentials = new NetworkCredential(from, appPass);
                        smtp.Send(mail);
                    }
                }

                MessageBox.Show("Özet e‑posta gönderildi (.txt ekli).", "Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // İstersen gönderimden sonra sıfırla:
                // _buffer.Clear();
                // txtLog.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("E‑posta gönderilemedi: " + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                try { if (tempPath != null && File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            }
        }

        private void Form1_Load_1(object sender, EventArgs e)
        {
            this.TopMost = true;
        }
    }
}