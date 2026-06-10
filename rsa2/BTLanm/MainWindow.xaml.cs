using System;
using System.Numerics;
using System.Windows;
using Microsoft.Win32;
using System.IO;
using System.IO.Compression;
using System.Xml;
using System.Text;
using System.Linq;

// Thư viện xử lý PDF và Ảnh
using UglyToad.PdfPig;
using Tesseract;

namespace BTLANM
{
    public partial class MainWindow : Window
    {
        private readonly RsaManualService _rsa = new RsaManualService();

        private BigInteger _currentE, _currentD, _currentN;
        private bool _keysReady = false;

        public MainWindow()
        {
            InitializeComponent();
        }

        // ==================== TAB 1: TẠO KHÓA ====================
        private void BtnRandomPrimes_Click(object sender, RoutedEventArgs e)
        {
            var (p, q) = _rsa.GenerateRandomPrimes(256);

            txtP.Text = p.ToString();
            txtQ.Text = q.ToString();

            MessageBox.Show($"Đã tạo ngẫu nhiên P, Q (256-bit).\nBạn hãy nhấn 'Tạo khóa' để tiếp tục.",
                "Sinh ngẫu nhiên thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnGenerateKeys_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!BigInteger.TryParse(txtP.Text.Trim(), out BigInteger p) ||
                    !BigInteger.TryParse(txtQ.Text.Trim(), out BigInteger q))
                {
                    MessageBox.Show("Vui lòng nhập P và Q là các số nguyên hợp lệ!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                bool isP_Prime = RsaManualService.IsPrime(p);
                bool isQ_Prime = RsaManualService.IsPrime(q);

                if (!isP_Prime || !isQ_Prime)
                {
                    MessageBox.Show("Cả P và Q (hoặc 1 trong 2) không phải là số nguyên tố!", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var (genE, genD, genN) = _rsa.GenerateKeys(p, q);

                _currentE = genE;
                _currentD = genD;
                _currentN = genN;
                _keysReady = true;

                txtE.Text = genE.ToString();
                txtN_Pub.Text = genN.ToString();
                txtD.Text = genD.ToString();
                txtN_Priv.Text = genN.ToString();

                txtVerifyE.Text = genE.ToString();
                txtVerifyN.Text = genN.ToString();

                MessageBox.Show(
                    $"✅ Tạo khóa RSA thành công!\n\nĐộ dài Modulus N: {genN.GetBitLength()} bits.",
                    "Tạo khóa thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnClearKeys_Click(object sender, RoutedEventArgs e)
        {
            txtP.Clear(); txtQ.Clear();
            txtE.Clear(); txtN_Pub.Clear();
            txtD.Clear(); txtN_Priv.Clear();

            _rsa.ResetKeys();
            _currentE = _currentD = _currentN = 0;
            _keysReady = false;
        }

        // ==================== TAB 2: CÁC HÀM XỬ LÝ FILE & KÝ ====================
        private void BtnLoadText_Click(object sender, RoutedEventArgs e)
        {
            txtInputData.Text = "Xin chào! Đây là văn bản mẫu để kiểm tra chữ ký số RSA.\nNhóm 4 - Học phần IT6070 An ninh mạng.";
        }

        private void BtnLoadFile_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog();
                openFileDialog.Title = "Chọn tệp cần ký";
                openFileDialog.Filter = "All Supported Files|*.txt;*.docx;*.pdf;*.png;*.jpg;*.jpeg";

                if (openFileDialog.ShowDialog() == true)
                {
                    string filePath = openFileDialog.FileName;
                    string extension = Path.GetExtension(filePath).ToLower();
                    string fileContent = "";

                    if (extension == ".docx") fileContent = ReadDocxText(filePath);
                    else if (extension == ".pdf") fileContent = ReadPdfText(filePath);
                    else if (extension == ".png" || extension == ".jpg" || extension == ".jpeg") fileContent = ReadImageText(filePath);
                    else fileContent = File.ReadAllText(filePath);

                    txtInputData.Text = fileContent;
                    MessageBox.Show($"Đã tải thành công dữ liệu từ tệp:\n{filePath}", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể đọc file.\nLỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- CÁC HÀM ĐỌC ĐỊNH DẠNG ĐẶC BIỆT ---
        private string ReadDocxText(string filePath)
        {
            StringBuilder sb = new StringBuilder();
            using (ZipArchive archive = ZipFile.OpenRead(filePath))
            {
                ZipArchiveEntry entry = archive.GetEntry("word/document.xml");
                if (entry != null)
                {
                    using (Stream stream = entry.Open())
                    {
                        XmlDocument xmlDoc = new XmlDocument();
                        xmlDoc.Load(stream);
                        XmlNamespaceManager nsmgr = new XmlNamespaceManager(xmlDoc.NameTable);
                        nsmgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main");

                        XmlNodeList paragraphs = xmlDoc.SelectNodes("//w:p", nsmgr);
                        if (paragraphs != null)
                        {
                            foreach (XmlNode p in paragraphs)
                            {
                                XmlNodeList textNodes = p.SelectNodes(".//w:t", nsmgr);
                                if (textNodes != null)
                                {
                                    foreach (XmlNode t in textNodes) sb.Append(t.InnerText);
                                }
                                sb.AppendLine();
                            }
                        }
                    }
                }
            }
            return sb.ToString().TrimEnd();
        }

        private string ReadPdfText(string filePath)
        {
            StringBuilder sb = new StringBuilder();
            using (UglyToad.PdfPig.PdfDocument document = UglyToad.PdfPig.PdfDocument.Open(filePath))
            {
                foreach (UglyToad.PdfPig.Content.Page page in document.GetPages())
                {
                    var words = page.GetWords().Select(w => w.Text);
                    sb.AppendLine(string.Join(" ", words));
                }
            }
            return sb.ToString().TrimEnd();
        }

        private string ReadImageText(string filePath)
        {
            try
            {
                using (var engine = new TesseractEngine(@"./tessdata", "vie+eng", EngineMode.Default))
                {
                    byte[] imageBytes = File.ReadAllBytes(filePath);
                    using (var img = Pix.LoadFromMemory(imageBytes))
                    {
                        using (var page = engine.Process(img))
                        {
                            return page.GetText().TrimEnd();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return $"[LỖI OCR]: Không thể đọc chữ từ ảnh.\nChi tiết: {ex.Message}";
            }
        }

        // --- CÁC HÀM LƯU FILE ---
        private void BtnSaveText_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtInputData.Text)) return;
            SaveFileDialog sfd = new SaveFileDialog() { Filter = "Text files (*.txt)|*.txt", FileName = "VanBanCanKy.txt" };
            if (sfd.ShowDialog() == true)
            {
                File.WriteAllText(sfd.FileName, txtInputData.Text);
                MessageBox.Show("Lưu văn bản thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void BtnSaveSignature_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSignature.Text)) return;
            SaveFileDialog sfd = new SaveFileDialog() { Filter = "Text files (*.txt)|*.txt", FileName = "ChuKyRSA.txt" };
            if (sfd.ShowDialog() == true)
            {
                File.WriteAllText(sfd.FileName, txtSignature.Text);
                MessageBox.Show("Lưu chữ ký thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // --- NÚT TẠO CHỮ KÝ ---
        private void BtnSign_Click(object sender, RoutedEventArgs e)
        {
            if (!_keysReady || _currentD == 0 || _currentN == 0)
            {
                MessageBox.Show("Vui lòng tạo khóa ở Tab 1 trước!", "Chưa có khóa", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtInputData.Text))
            {
                MessageBox.Show("Vui lòng nhập văn bản cần ký!", "Thiếu nội dung", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string cleanInput = txtInputData.Text.Trim();
                string hashHex = RsaManualService.ComputeSHA256Hex(cleanInput);
                txtHash.Text = hashHex;

                string signature = _rsa.SignHash(hashHex);
                txtSignature.Text = signature;

                MessageBox.Show("✅ Ký văn bản thành công!", "Ký thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi ký: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnTransfer_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtSignature.Text)) return;
            txtVerifyData.Text = txtInputData.Text;
            txtVerifySignature.Text = txtSignature.Text;
            tabVerify.IsSelected = true;
        }

        private void BtnClearSign_Click(object sender, RoutedEventArgs e)
        {
            txtInputData.Clear(); txtHash.Clear(); txtSignature.Clear();
        }

        // ==================== TAB 3: XÁC NHẬN ====================
        private void BtnLoadVerifyData_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog ofd = new OpenFileDialog() { Title = "Chọn tệp văn bản", Filter = "All Supported Files|*.txt;*.docx;*.pdf;*.png;*.jpg;*.jpeg" };
                if (ofd.ShowDialog() == true)
                {
                    string filePath = ofd.FileName;
                    string ext = Path.GetExtension(filePath).ToLower();

                    if (ext == ".docx") txtVerifyData.Text = ReadDocxText(filePath);
                    else if (ext == ".pdf") txtVerifyData.Text = ReadPdfText(filePath);
                    else if (ext == ".png" || ext == ".jpg" || ext == ".jpeg") txtVerifyData.Text = ReadImageText(filePath);
                    else txtVerifyData.Text = File.ReadAllText(filePath);
                }
            }
            catch (Exception ex) { MessageBox.Show($"Lỗi đọc file: {ex.Message}", "Lỗi"); }
        }

        private void BtnLoadVerifySignature_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog ofd = new OpenFileDialog() { Title = "Chọn tệp chữ ký", Filter = "Text files (*.txt)|*.txt" };
                if (ofd.ShowDialog() == true) txtVerifySignature.Text = File.ReadAllText(ofd.FileName);
            }
            catch (Exception ex) { MessageBox.Show($"Lỗi đọc file: {ex.Message}", "Lỗi"); }
        }

        private void BtnVerify_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtVerifyData.Text) || string.IsNullOrWhiteSpace(txtVerifySignature.Text))
            {
                MessageBox.Show("Thiếu văn bản hoặc chữ ký để xác thực!", "Thiếu dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!BigInteger.TryParse(txtVerifyE.Text.Trim(), out BigInteger verifyE) ||
                !BigInteger.TryParse(txtVerifyN.Text.Trim(), out BigInteger verifyN))
            {
                MessageBox.Show("Khóa công khai E hoặc N không hợp lệ!", "Khóa không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string computedHash = RsaManualService.ComputeSHA256Hex(txtVerifyData.Text.Trim());
                string cleanSig = txtVerifySignature.Text.Replace("\r", "").Replace("\n", "").Trim();
                string[] segments = cleanSig.Split(new char[] { '-' }, StringSplitOptions.RemoveEmptyEntries);

                bool isSignatureFormatBad = false;
                bool isSignatureAltered = false;
                StringBuilder sb = new StringBuilder();

                if (segments.Length != 64)
                {
                    isSignatureFormatBad = true;
                }
                else
                {
                    foreach (string seg in segments)
                    {
                        if (!BigInteger.TryParse(seg.Trim(), out BigInteger sigVal))
                        {
                            isSignatureFormatBad = true;
                            break;
                        }

                        // Giải mã
                        BigInteger m = BigInteger.ModPow(sigVal, verifyE, verifyN);

                        // BẢO VỆ CHỐNG TRÀN BỘ NHỚ KHI GIẢI MÃ:
                        // Chỉ ép kiểu (int) khi m thực sự nằm trong chuẩn ký tự Hex (0-15).
                        // Nếu m lớn hơn 15, chứng tỏ khóa sai hoặc chữ ký giả mạo.
                        if (m < 0 || m > 15)
                        {
                            isSignatureAltered = true;
                            sb.Append("?"); // Ký tự rác báo lỗi
                        }
                        else
                        {
                            sb.Append(((int)m).ToString("x")); // "x" để xuất ra ký tự hex viết thường
                        }
                    }
                }
              

                // ==========================================
                // HIỂN THỊ THÔNG BÁO
                // ==========================================

                // Lỗi 1: Chữ ký bị sai định dạng hoặc bị sửa số bên trong
                if (isSignatureFormatBad || isSignatureAltered)
                {
                    MessageBox.Show("Xác minh thất bại! Chữ ký không toàn vẹn", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string recoveredHash = sb.ToString();

                // Lỗi 2: Chữ ký đúng chuẩn nhưng mã băm lệch với văn bản
                if (!recoveredHash.Equals(computedHash, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Xác minh thất bại! Văn bản không toàn vẹn", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Thành công: Mọi thứ đều khớp
                MessageBox.Show("Xác minh thành công! Văn bản và chữ ký toàn vẹn", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi kỹ thuật:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnClearVerify_Click(object sender, RoutedEventArgs e)
        {
            txtVerifyData.Clear(); txtVerifySignature.Clear();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}