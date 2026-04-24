using Microsoft.Win32;
using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SteganographyPVD
{
    public partial class MainWindow : Window
    {
        private System.Drawing.Bitmap? _originalBitmap;
        private System.Drawing.Bitmap? _stegoBitmap;
        private string? _originalFilePath;

        public MainWindow()
        {
            InitializeComponent();
            UpdateAsciiInfo(); 
            UpdatePixelPreviews();
        }

        private void Tab_Checked(object sender, RoutedEventArgs e)
        {
            if (PairScrollViewer == null) return;
            bool isPair = PairTabRadio.IsChecked == true;
            PairScrollViewer.Visibility  = isPair ? Visibility.Visible : Visibility.Collapsed;
            ImageScrollViewer.Visibility = isPair ? Visibility.Collapsed : Visibility.Visible;
        }

        private void InputMode_Changed(object sender, RoutedEventArgs e)
        {
            if (CharInputPanel == null) return;
            bool isChar = CharModeRadio.IsChecked == true;
            CharInputPanel.Visibility = isChar ? Visibility.Visible : Visibility.Collapsed;
            BinInputPanel.Visibility  = isChar ? Visibility.Collapsed : Visibility.Visible;
        }

        private void CharInput_TextChanged(object sender, TextChangedEventArgs e)
            => UpdateAsciiInfo();

        private void UpdateAsciiInfo()
        {
            if (CharInput == null || AsciiInfoLabel == null) return;
            string text = CharInput.Text;
            if (text.Length == 0)
            {
                AsciiInfoLabel.Text = "";
                return;
            }
            char c    = text[0];
            int code  = c;
            string bin = Convert.ToString(code, 2).PadLeft(8, '0');
            AsciiInfoLabel.Text = $"ASCII: {code}  |  Бінарно: {bin}";
        }

        private void PixelInput_TextChanged(object sender, TextChangedEventArgs e)
            => UpdatePixelPreviews();

        private void UpdatePixelPreviews()
        {
            if (P1ColorPreview == null) return;
            if (int.TryParse(P1Input?.Text, out int v1) && v1 >= 0 && v1 <= 255)
                P1ColorPreview.Background = GrayBrush(v1);
            if (int.TryParse(P2Input?.Text, out int v2) && v2 >= 0 && v2 <= 255)
                P2ColorPreview.Background = GrayBrush(v2);
        }

        private void EmbedButton_Click(object sender, RoutedEventArgs e)
        {
            if (!TryParsePixel(P1Input.Text, "P₁", out int p1)) return;
            if (!TryParsePixel(P2Input.Text, "P₂", out int p2)) return;

            string secretBits;
            if (CharModeRadio.IsChecked == true)
            {
                if (CharInput.Text.Length == 0)
                {
                    ShowPairStatus("Введіть символ для вбудовування.", isError: true);
                    return;
                }
                int code  = CharInput.Text[0];
                secretBits = Convert.ToString(code, 2).PadLeft(8, '0');
            }
            else
            {
                secretBits = BinInput.Text.Trim();
                foreach (char ch in secretBits)
                    if (ch != '0' && ch != '1')
                    {
                        ShowPairStatus("Бінарний рядок може містити тільки '0' і '1'.", isError: true);
                        return;
                    }
                if (secretBits.Length == 0)
                {
                    ShowPairStatus("Введіть бінарний рядок.", isError: true);
                    return;
                }
            }

            PvdEmbedResult result = PvdService.EmbedInPair(p1, p2, secretBits);

            DisplayEmbedSteps(result, secretBits);

            P1NewInput.Text = result.P1New.ToString();
            P2NewInput.Text = result.P2New.ToString();

            ShowPairStatus("Вбудовування виконано успішно!", isError: false);
        }

        private void DisplayEmbedSteps(PvdEmbedResult r, string originalBits)
        {
            StepsPanel.Children.Clear();
            StepsPlaceholder.Visibility = Visibility.Collapsed;

            string fullBinary = originalBits.Length >= 8
                ? originalBits[..8]
                : originalBits.PadRight(8, '?');

            AddStepRow("1.  d = |P₂ − P₁|",
                $"|{r.P2} − {r.P1}| = {r.D}", highlight: false);

            AddStepRow("2.  Інтервал [l, u]",
                $"[{r.Lower}, {r.Upper}]", highlight: false);
            AddStepRow("    Кількість бітів n",
                r.N.ToString(), highlight: true);
            AddSeparator();

            AddStepRow("3.  Бінарне повідомлення (8 біт)",
                fullBinary, highlight: false);
            AddStepRow($"    Перші {r.N} бітів",
                $"{r.BitsEmbedded}  →  b = {r.B}₁₀", highlight: true);
            AddSeparator();

            AddStepRow("4.  d' = l + b",
                $"{r.Lower} + {r.B} = {r.DNew}", highlight: false);
            AddSeparator();

            AddStepRow("5.  m = d' − d",
                $"{r.DNew} − {r.D} = {r.M}", highlight: false);
            AddStepRow("    δP₁ = ⌊|m|/2⌋",
                $"⌊{Math.Abs(r.M)}/2⌋ = {r.DeltaP1}", highlight: false);
            AddStepRow("    δP₂ = ⌈|m|/2⌉",
                $"⌈{Math.Abs(r.M)}/2⌉ = {r.DeltaP2}", highlight: false);
            AddSeparator();

            (string op1, string op2) = BuildCorrectionStrings(r);
            AddStepRow("6.  Корекція P₁'", op1, highlight: r.Shift == 0);
            AddStepRow("    Корекція P₂'", op2, highlight: r.Shift == 0);

            if (r.Shift != 0)
            {
                AddSeparator();
                string shiftSign = r.Shift > 0 ? "+" : "−";
                int absShift = Math.Abs(r.Shift);
                AddStepRow("7.  Зсув (вихід за межі [0, 255])",
                    $"offset = {shiftSign}{absShift}", highlight: false,
                    valueColor: "#E67E22");
                AddStepRow("    P₁' після зсуву",
                    $"{r.P1Raw} {shiftSign} {absShift} = {r.P1New}", highlight: true);
                AddStepRow("    P₂' після зсуву",
                    $"{r.P2Raw} {shiftSign} {absShift} = {r.P2New}", highlight: true);
            }

            AddSeparator();
            AddStepRow("✓   Перевірка |P₂' − P₁'|",
                $"|{r.P2New} − {r.P1New}| = {r.VerifyD}",
                highlight: false,
                valueColor: r.VerifyD == r.DNew ? "#27AE60" : "#C0392B");

            UpdatePixelComparison(r);
        }

        private static (string Op1, string Op2) BuildCorrectionStrings(PvdEmbedResult r)
        {
            if (r.M == 0)
                return ($"P₁' = {r.P1}  (без змін)", $"P₂' = {r.P2}  (без змін)");

            bool p2gep1 = r.P2 >= r.P1;
            bool growing = r.M > 0;

            string sign1 = (growing ^ p2gep1) ? "+" : "−";  
            string sign2 = (growing ^ p2gep1) ? "−" : "+";  

            string op1 = $"P₁' = {r.P1} {sign1} {r.DeltaP1} = {r.P1Raw}";
            string op2 = $"P₂' = {r.P2} {sign2} {r.DeltaP2} = {r.P2Raw}";

            return (op1, op2);
        }

        private void UpdatePixelComparison(PvdEmbedResult r)
        {
            P1OrigColor.Background = GrayBrush(r.P1);
            P2OrigColor.Background = GrayBrush(r.P2);
            P1NewColor.Background  = GrayBrush(r.P1New);
            P2NewColor.Background  = GrayBrush(r.P2New);

            P1OrigLabel.Text = $"P₁ = {r.P1}";
            P2OrigLabel.Text = $"P₂ = {r.P2}";
            P1NewLabel.Text  = $"P₁' = {r.P1New}";
            P2NewLabel.Text  = $"P₂' = {r.P2New}";

            PixelComparisonBorder.Visibility = Visibility.Visible;
        }

        private void ExtractPairButton_Click(object sender, RoutedEventArgs e)
        {
            if (!TryParsePixel(P1NewInput.Text, "P₁'", out int p1n)) return;
            if (!TryParsePixel(P2NewInput.Text, "P₂'", out int p2n)) return;

            PvdExtractResult r = PvdService.ExtractFromPair(p1n, p2n);
            DisplayExtractResult(r);
            ShowExtractStatus("Вилучення виконано успішно!", isError: false);
        }

        private void DisplayExtractResult(PvdExtractResult r)
        {
            ExtractResultPanel.Children.Clear();

            AddExtractRow("d = |P₂ − P₁|",
                $"|{r.P2} − {r.P1}| = {r.D}");

            AddExtractRow("Інтервал → n бітів",
                $"[{r.Lower}, {r.Upper}]  →  n = {r.N}");

            AddExtractRow("b = d − l",
                $"{r.D} − {r.Lower} = {r.B}");

            AddExtractRow($"Двійковий ({r.N} біт)",
                r.Bits, isResult: true);
        }

        private void ImgMode_Changed(object sender, RoutedEventArgs e)
        {
            if (HideImgPanel == null) return;
            bool isHide = HideImgRadio.IsChecked == true;
            HideImgPanel.Visibility    = isHide ? Visibility.Visible : Visibility.Collapsed;
            ExtractImgPanel.Visibility = isHide ? Visibility.Collapsed : Visibility.Visible;
            ResetImageResult();
        }

        private void LoadImageButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Зображення (*.png;*.bmp)|*.png;*.bmp",
                Title  = "Оберіть зображення"
            };
            if (dialog.ShowDialog() != true) return;

            _originalFilePath = dialog.FileName;
            _originalBitmap   = new System.Drawing.Bitmap(_originalFilePath);

            OriginalImagePreview.Source = BitmapToImageSource(_originalBitmap);
            ImgFileNameLabel.Text = System.IO.Path.GetFileName(_originalFilePath);
            ImgSizeLabel.Text = $"{_originalBitmap.Width} × {_originalBitmap.Height} пікселів";

            ResetImageResult();
        }

        private void EmbedImageButton_Click(object sender, RoutedEventArgs e)
        {
            if (_originalBitmap == null)
            {
                ShowImgStatus("Спочатку завантажте зображення.", isError: true);
                return;
            }
            string msg = ImgMessageInput.Text;
            if (string.IsNullOrEmpty(msg))
            {
                ShowImgStatus("Введіть текст для приховування.", isError: true);
                return;
            }

            try
            {
                _stegoBitmap = PvdService.EmbedInImage(_originalBitmap, msg);

                StegoImagePreview.Source  = BitmapToImageSource(_stegoBitmap);
                CompareOrigImage.Source   = BitmapToImageSource(_originalBitmap);
                CompareStegoImage.Source  = BitmapToImageSource(_stegoBitmap);

                ImgResultPlaceholder.Visibility  = Visibility.Collapsed;
                ImgResultBorder.Visibility       = Visibility.Visible;
                SaveImgButton.Visibility         = Visibility.Visible;
                ImgComparisonBorder.Visibility   = Visibility.Visible;

                int msgBytes    = Encoding.UTF8.GetByteCount(msg);
                int msgBits     = msgBytes * 8 + 32;
                int capacity    = PvdService.ComputeCapacityBits(
                    PvdService.ToGrayscale(_originalBitmap));
                int pairs       = (_originalBitmap.Width / 2) * _originalBitmap.Height;
                int usedPercent = (int)Math.Round(msgBits * 100.0 / capacity);

                ImgStatsLabel.Text =
                    $"Розмір зображення: {_originalBitmap.Width} × {_originalBitmap.Height} пікс.\n" +
                    $"Ємність зображення: {capacity} біт  (~{capacity / 8} байт)\n" +
                    $"Пар пікселів: {pairs}\n" +
                    $"Повідомлення: {msgBytes} байт = {msgBytes * 8} біт\n" +
                    $"З заголовком: {msgBits} біт  ({usedPercent}% ємності)";

                ImgStatsBorder.Visibility = Visibility.Visible;

                ShowImgStatus("Повідомлення успішно вбудовано!", isError: false);
            }
            catch (Exception ex)
            {
                ShowImgStatus($"Помилка: {ex.Message}", isError: true);
            }
        }

        private void ExtractImageButton_Click(object sender, RoutedEventArgs e)
        {
            if (_originalBitmap == null)
            {
                ShowImgStatus("Спочатку завантажте зображення.", isError: true);
                return;
            }

            try
            {
                string message = PvdService.ExtractFromImage(_originalBitmap);

                ExtractedImgOutput.Text            = message;
                ExtractedImgTitle.Visibility       = Visibility.Visible;
                ExtractedImgOutput.Visibility      = Visibility.Visible;

                ShowImgStatus("Повідомлення успішно вилучено!", isError: false);
            }
            catch (Exception ex)
            {
                ShowImgStatus($"{ex.Message}", isError: true);
            }
        }

        private void SaveImageButton_Click(object sender, RoutedEventArgs e)
        {
            if (_stegoBitmap == null) return;

            string ext = _originalFilePath != null
                ? System.IO.Path.GetExtension(_originalFilePath).ToLower()
                : ".png";

            var dialog = new SaveFileDialog
            {
                Filter      = "PNG зображення (*.png)|*.png|BMP зображення (*.bmp)|*.bmp",
                FilterIndex = ext == ".bmp" ? 2 : 1,
                FileName    = "stego_pvd" + ext,
                Title       = "Зберегти стего-зображення"
            };
            if (dialog.ShowDialog() != true) return;

            string saveExt = System.IO.Path.GetExtension(dialog.FileName).ToLower();
            var format = saveExt == ".bmp"
                ? System.Drawing.Imaging.ImageFormat.Bmp
                : System.Drawing.Imaging.ImageFormat.Png;

            _stegoBitmap.Save(dialog.FileName, format);
            ShowImgStatus($"Збережено: {System.IO.Path.GetFileName(dialog.FileName)}", isError: false);
        }

        private void AddStepRow(string label, string value,
                                bool highlight, string? valueColor = null)
        {
            var grid = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var labelBlock = new TextBlock
            {
                Text       = label,
                FontSize   = 13,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x55, 0x55, 0x55)),
                VerticalAlignment = VerticalAlignment.Center
            };

            var resolvedColor = valueColor != null
                ? (System.Windows.Media.Brush)new SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(valueColor))
                : highlight
                    ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0x7A, 0xCC))
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x22, 0x22, 0x22));

            var valueBlock = new TextBlock
            {
                Text       = value,
                FontSize   = 13,
                FontWeight = highlight ? FontWeights.Bold : FontWeights.Normal,
                Foreground = resolvedColor,
                VerticalAlignment = VerticalAlignment.Center,
                Margin     = new Thickness(12, 0, 0, 0)
            };

            Grid.SetColumn(valueBlock, 1);
            grid.Children.Add(labelBlock);
            grid.Children.Add(valueBlock);
            StepsPanel.Children.Add(grid);
        }

        private void AddSeparator()
        {
            StepsPanel.Children.Add(new Separator
            {
                Margin     = new Thickness(0, 5, 0, 5),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE2, 0xE8, 0xF0))
            });
        }

        private void AddExtractRow(string label, string value, bool isResult = false)
        {
            var grid = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var labelBlock = new TextBlock
            {
                Text       = label,
                FontSize   = 13,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x55, 0x55, 0x55))
            };

            var valueBlock = new TextBlock
            {
                Text       = value,
                FontSize   = isResult ? 15 : 13,
                FontWeight = isResult ? FontWeights.Bold : FontWeights.Normal,
                Foreground = isResult
                    ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x27, 0xAE, 0x60))
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0x7A, 0xCC)),
                Margin = new Thickness(12, 0, 0, 0)
            };

            Grid.SetColumn(valueBlock, 1);
            grid.Children.Add(labelBlock);
            grid.Children.Add(valueBlock);
            ExtractResultPanel.Children.Add(grid);
        }

        private void ShowPairStatus(string message, bool isError)
            => ShowStatus(EmbedStatusLabel, EmbedStatusBorder, message, isError);

        private void ShowExtractStatus(string message, bool isError)
            => ShowStatus(ExtractStatusLabel, ExtractStatusBorder, message, isError);

        private void ShowImgStatus(string message, bool isError)
            => ShowStatus(ImgStatusLabel, ImgStatusBorder, message, isError);

        private static void ShowStatus(TextBlock label, Border border, string message, bool isError)
        {
            label.Text = message;

            border.Background = new SolidColorBrush(isError
                ? System.Windows.Media.Color.FromRgb(0xFF, 0xF0, 0xF0)
                : System.Windows.Media.Color.FromRgb(0xF0, 0xFF, 0xF4));

            border.BorderBrush = new SolidColorBrush(isError
                ? System.Windows.Media.Color.FromRgb(0xFC, 0xC2, 0xC2)
                : System.Windows.Media.Color.FromRgb(0x9A, 0xE6, 0xB4));

            border.BorderThickness = new Thickness(1);

            label.Foreground = new SolidColorBrush(isError
                ? System.Windows.Media.Color.FromRgb(0xC5, 0x30, 0x30)
                : System.Windows.Media.Color.FromRgb(0x27, 0x6B, 0x3E));

            border.Visibility = Visibility.Visible;
        }

        private void ResetImageResult()
        {
            ImgResultPlaceholder.Visibility = Visibility.Visible;
            ImgResultBorder.Visibility      = Visibility.Collapsed;
            ImgStatsBorder.Visibility       = Visibility.Collapsed;
            ImgStatusBorder.Visibility      = Visibility.Collapsed;
            SaveImgButton.Visibility        = Visibility.Collapsed;
            ImgComparisonBorder.Visibility  = Visibility.Collapsed;
            ExtractedImgTitle.Visibility    = Visibility.Collapsed;
            ExtractedImgOutput.Visibility   = Visibility.Collapsed;
            ExtractedImgOutput.Text         = string.Empty;
            _stegoBitmap = null;
        }


        private static BitmapImage BitmapToImageSource(System.Drawing.Bitmap bitmap)
        {
            using var ms = new MemoryStream();
            bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            ms.Position = 0;

            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption  = BitmapCacheOption.OnLoad;
            image.StreamSource = ms;
            image.EndInit();
            image.Freeze();
            return image;
        }

        private static SolidColorBrush GrayBrush(int value)
        {
            byte v = (byte)Math.Clamp(value, 0, 255);
            return new SolidColorBrush(System.Windows.Media.Color.FromRgb(v, v, v));
        }

        private bool TryParsePixel(string text, string fieldName, out int value)
        {
            if (int.TryParse(text, out value) && value >= 0 && value <= 255)
                return true;

            ShowPairStatus($"Поле «{fieldName}» має бути цілим числом від 0 до 255.", isError: true);
            return false;
        }
    }
}
