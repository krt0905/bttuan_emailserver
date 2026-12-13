using EmailSender.Core.Models;
using EmailSender.Core.Services;
using EmailSender.Core.Validation;

namespace EmailSender.WinForms;

/// <summary>
/// Main application form. Collects user input, validates it, builds the
/// MIME message and submits it via <see cref="SmtpEmailService"/>.
/// All SMTP work happens on a background task so the UI never freezes.
/// </summary>
public sealed class MainForm : Form
{
    private readonly TextBox _senderAddressBox;
    private readonly TextBox _appPasswordBox;
    private readonly TextBox _recipientBox;
    private readonly TextBox _subjectBox;
    private readonly TextBox _bodyBox;
    private readonly ListBox _attachmentList;
    private readonly Button _selectFileButton;
    private readonly Button _removeAttachmentButton;
    private readonly Button _sendButton;
    private readonly Label _statusLabel;
    private readonly List<string> _attachmentPaths = new();

    private bool _isSending;

    public MainForm()
    {
        Text = "Gmail SMTP Email Sender";
        Font = new Font("Segoe UI", 9.75f);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(640, 640);
        Size = new Size(720, 760);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 3,
            RowCount = 9,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));

        _senderAddressBox = new TextBox { Dock = DockStyle.Fill };
        _appPasswordBox = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
        _recipientBox = new TextBox { Dock = DockStyle.Fill };
        _subjectBox = new TextBox { Dock = DockStyle.Fill };
        _bodyBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            AcceptsReturn = true,
            AcceptsTab = false,
        };
        _attachmentList = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        _selectFileButton = new Button { Text = "Chọn tệp…", Dock = DockStyle.Fill };
        _removeAttachmentButton = new Button { Text = "Xóa tệp", Dock = DockStyle.Fill };
        _sendButton = new Button { Text = "Gửi Email", Dock = DockStyle.Fill, Height = 36 };
        _statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
        };

        layout.Controls.Add(new Label { Text = "Gmail người gửi:", TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        layout.Controls.Add(_senderAddressBox, 1, 0);
        layout.SetColumnSpan(_senderAddressBox, 2);

        layout.Controls.Add(new Label { Text = "App Password:", TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        layout.Controls.Add(_appPasswordBox, 1, 1);
        layout.SetColumnSpan(_appPasswordBox, 2);

        layout.Controls.Add(new Label { Text = "Người nhận:", TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        layout.Controls.Add(_recipientBox, 1, 2);
        layout.SetColumnSpan(_recipientBox, 2);

        layout.Controls.Add(new Label { Text = "Tiêu đề:", TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
        layout.Controls.Add(_subjectBox, 1, 3);
        layout.SetColumnSpan(_subjectBox, 2);

        layout.Controls.Add(new Label { Text = "Nội dung:", TextAlign = ContentAlignment.MiddleLeft }, 0, 4);
        layout.Controls.Add(_bodyBox, 1, 4);
        layout.SetColumnSpan(_bodyBox, 2);

        layout.Controls.Add(new Label { Text = "Tệp đính kèm:", TextAlign = ContentAlignment.MiddleLeft }, 0, 5);
        layout.Controls.Add(_attachmentList, 1, 5);
        layout.Controls.Add(_selectFileButton, 2, 5);

        layout.Controls.Add(new Label(), 0, 6);
        layout.Controls.Add(new Label(), 1, 6);
        layout.Controls.Add(_removeAttachmentButton, 2, 6);

        layout.Controls.Add(new Label(), 0, 7);
        layout.Controls.Add(_sendButton, 1, 7);

        layout.Controls.Add(new Label { Text = "Trạng thái:", TextAlign = ContentAlignment.MiddleLeft }, 0, 8);
        layout.Controls.Add(_statusLabel, 1, 8);
        layout.SetColumnSpan(_statusLabel, 2);

        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        Controls.Add(layout);

        _selectFileButton.Click += OnSelectFileClick;
        _removeAttachmentButton.Click += OnRemoveAttachmentClick;
        _sendButton.Click += OnSendClick;

        AcceptButton = _sendButton;
    }

    private void OnSelectFileClick(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Chọn tệp đính kèm",
            Filter = "Tất cả tệp (*.*)|*.*|PDF|*.pdf|Văn bản|*.txt|Word|*.docx|Excel|*.xlsx|Ảnh|*.png;*.jpg;*.jpeg",
            Multiselect = true,
            CheckFileExists = true,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        foreach (var path in dialog.FileNames)
        {
            if (!_attachmentPaths.Contains(path, StringComparer.OrdinalIgnoreCase))
            {
                _attachmentPaths.Add(path);
            }
        }

        RefreshAttachmentList();
    }

    private void OnRemoveAttachmentClick(object? sender, EventArgs e)
    {
        if (_attachmentList.SelectedItem is string selected && _attachmentPaths.Remove(selected))
        {
            RefreshAttachmentList();
        }
    }

    private void RefreshAttachmentList()
    {
        _attachmentList.BeginUpdate();
        _attachmentList.Items.Clear();
        foreach (var path in _attachmentPaths)
        {
            string sizeText;
            try
            {
                var length = new FileInfo(path).Length;
                sizeText = length switch
                {
                    >= 1024 * 1024 => $"{length / (1024.0 * 1024.0):F1} MB",
                    >= 1024 => $"{length / 1024.0:F1} KB",
                    _ => $"{length} B",
                };
            }
            catch (IOException)
            {
                sizeText = "không đọc được";
            }

            _attachmentList.Items.Add($"{Path.GetFileName(path)} — {sizeText} — {path}");
        }
        _attachmentList.EndUpdate();
    }

    private async void OnSendClick(object? sender, EventArgs e)
    {
        if (_isSending)
        {
            return; // Prevent duplicate submissions.
        }

        var request = new EmailMessageRequest
        {
            SenderAddress = _senderAddressBox.Text.Trim(),
            AppPassword = _appPasswordBox.Text,
            RecipientAddress = _recipientBox.Text.Trim(),
            Subject = _subjectBox.Text.Trim(),
            Body = _bodyBox.Text,
            AttachmentPaths = _attachmentPaths.ToArray(),
        };

        var errors = EmailValidationService.Validate(request);
        if (errors.Count > 0)
        {
            SetStatus("Lỗi nhập liệu: " + string.Join(" ", errors), isError: true);
            MessageBox.Show(this, string.Join(Environment.NewLine, errors), "Dữ liệu chưa hợp lệ",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var estimated = EmailMessageBuilder.EstimateSize(request);
        if (estimated is > EmailMessageBuilder.GmailMaxMessageSizeBytes)
        {
            SetStatus("Tổng dung lượng vượt giới hạn 25 MB của Gmail.", isError: true);
            MessageBox.Show(this,
                "Gmail giới hạn tổng dung lượng thư (kèm tệp đính kèm) ở 25 MB. Vui lòng giảm kích thước tệp.",
                "Tệp quá lớn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _isSending = true;
        _sendButton.Enabled = false;
        SetStatus("Đang kết nối và gửi email qua smtp.gmail.com:587 (STARTTLS)…", isError: false);

        try
        {
            var service = new SmtpEmailService();
            await using var _ = service.ConfigureAwait(false);

            var response = await Task.Run(() => service.SendAsync(request));

            SetStatus($"Gửi email thành công. Phản hồi SMTP: {response}", isError: false);
            MessageBox.Show(this, "Email đã được máy chủ SMTP chấp nhận.", "Thành công",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (MailKit.Security.AuthenticationException ex)
        {
            SetStatus("Xác thực thất bại: kiểm tra lại địa chỉ Gmail và App Password.", isError: true);
            MessageBox.Show(this,
                "Xác thực thất bại. Hãy chắc chắn bạn dùng App Password (16 ký tự) chứ không phải mật khẩu Google thường.\n\nChi tiết: " + Sanitize(ex.Message),
                "Lỗi xác thực", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (MailKit.ProtocolException ex)
        {
            SetStatus("Lỗi giao thức SMTP: " + Sanitize(ex.Message), isError: true);
            MessageBox.Show(this, "Lỗi giao thức SMTP: " + Sanitize(ex.Message), "Lỗi SMTP",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (System.Net.Sockets.SocketException ex)
        {
            SetStatus("Không thể kết nối tới smtp.gmail.com. Kiểm tra kết nối mạng.", isError: true);
            MessageBox.Show(this, "Không thể kết nối tới smtp.gmail.com:587.\n\nChi tiết: " + ex.Message,
                "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            SetStatus("Lỗi không xác định: " + Sanitize(ex.Message), isError: true);
            MessageBox.Show(this, "Đã xảy ra lỗi khi gửi email:\n" + Sanitize(ex.Message),
                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _isSending = false;
            _sendButton.Enabled = true;
        }
    }

    private void SetStatus(string text, bool isError)
    {
        _statusLabel.Text = text;
        _statusLabel.ForeColor = isError ? Color.Firebrick : Color.ForestGreen;
    }

    /// <summary>
    /// Removes anything that could look like credentials from exception text
    /// before it is shown to the user or written to any log.
    /// </summary>
    private static string Sanitize(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return message;
        }

        // MailKit never echoes passwords, but we defensively strip Base64-like
        // tokens of length >= 16 that could be mistaken for credentials.
        var parts = message.Split(' ');
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length >= 16 && IsBase64Like(parts[i]))
            {
                parts[i] = "***";
            }
        }

        return string.Join(' ', parts);
    }

    private static bool IsBase64Like(string token)
    {
        foreach (var c in token)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c is not '+' and not '/' and not '=')
            {
                return false;
            }
        }

        return true;
    }
}
