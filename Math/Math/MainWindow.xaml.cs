using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Globalization;

namespace MathTutor
{
    public partial class MainWindow : Window
    {
        private Random random = new Random();

        // Відповіді поточного завдання
        private double t_det, t_detX, t_detY, t_detZ;
        private double t_x, t_y, t_z;
        private int[,] matrixA = new int[3, 3];
        private int[] vectorB = new int[3];

        // Стан системи оцінювання
        private double currentScore = 50.0;
        private int attemptsOnCurrentProblem = 0;
        private bool problemSolved = false;
        private bool isManualGame = false;
        private bool certificateAwarded = false;

        // Етапи: 0..11
        private int currentStep = 0;

        private StringBuilder _log = new StringBuilder();
        private DateTime _loginTime;
        private string _userName = "";
        private int _problemCount = 0;
        private string trainerSolutionText = "";

        public MainWindow()
        {
            InitializeComponent();

            if (LoginOverlay != null) LoginOverlay.Visibility = Visibility.Visible;
            if (MainAppContent != null) MainAppContent.Visibility = Visibility.Collapsed;
            if (FinishOverlay != null) FinishOverlay.Visibility = Visibility.Collapsed;
            if (CertificateOverlay != null) CertificateOverlay.Visibility = Visibility.Collapsed;
        }

        //      СЕСІЯ КОРИСТУВАЧА

        private void StartSession_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LoginNameBox.Text)) { MessageBox.Show("Введіть ім'я."); return; }
            _userName = LoginNameBox.Text;
            _loginTime = DateTime.Now;
            StudentNameDisplay.Text = _userName;

            _log.Clear();
            _log.AppendLine($"Користувач: {_userName}");
            _log.AppendLine($"Час входу: {_loginTime:HH:mm}");
            _log.AppendLine($"Початковий рейтинг: {currentScore:F0}%");

            LoginOverlay.Visibility = Visibility.Collapsed;
            MainAppContent.Visibility = Visibility.Visible;
            UpdateScoreUI();
            GenerateSystem();
        }

        private void FinishWork_Click(object sender, RoutedEventArgs e) => FinishOverlay.Visibility = Visibility.Visible;

        private void SaveLogAndExit_Click(object sender, RoutedEventArgs e)
        {
            DateTime logoutTime = DateTime.Now;
            _log.AppendLine("--------------------------------");
            _log.AppendLine($"Кінцевий рейтинг: {currentScore:F0}%.");
            _log.AppendLine($"Час завершення: {logoutTime:HH:mm}");
            _log.AppendLine($"Відгук студента: {FeedbackInput.Text}");

            string finalLog = _log.ToString();
            string savedPath = "";

            try
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                string fileName = $"{_userName.Replace(" ", "_")}_{logoutTime:yyyyMMdd_HHmmss}.txt";
                savedPath = Path.Combine(folder, fileName);

                File.WriteAllText(savedPath, finalLog, Encoding.UTF8);
                File.SetAttributes(savedPath, FileAttributes.ReadOnly);

            }
            catch (Exception ex) { MessageBox.Show("Помилка збереження логу: " + ex.Message); }

            if (File.Exists(savedPath))
            {
                try { Process.Start("explorer.exe", $"/select, \"{savedPath}\""); } catch { }
            }

            Application.Current.Shutdown();
        }

        //      UI ЛОГІКА

        private void ManualInput_Toggled(object sender, RoutedEventArgs e)
        {
            bool man = ManualInputCheck.IsChecked == true;
            GenerateBtn.Visibility = man ? Visibility.Collapsed : Visibility.Visible;
            StartManualBtn.Visibility = man ? Visibility.Visible : Visibility.Collapsed;
            ManualModeWarning.Visibility = man ? Visibility.Visible : Visibility.Collapsed;
            SetMatrixReadOnly(!man);
            if (!man) GenerateSystem();
        }

        private void SetMatrixReadOnly(bool ro)
        {
            var brush = ro ? Brushes.White : new SolidColorBrush(Color.FromRgb(255, 250, 240));
            foreach (var tb in new[] { A11, A12, A13, B1, A21, A22, A23, B2, A31, A32, A33, B3 }) { tb.IsReadOnly = ro; tb.Background = brush; }
        }

        // При перемиканні режиму генеруємо нове рівняння
        private void HardMode_Toggled(object sender, RoutedEventArgs e) { GenerateSystem(); }

        private void UpdateUIState()
        {
            bool hard = HardModeCheck.IsChecked == true;

            Panel_Dx.Visibility = currentStep >= 2 ? Visibility.Visible : Visibility.Collapsed;
            Panel_Dy.Visibility = currentStep >= 4 ? Visibility.Visible : Visibility.Collapsed;
            Panel_Dz.Visibility = currentStep >= 6 ? Visibility.Visible : Visibility.Collapsed;
            Group_Roots.Visibility = currentStep >= 8 ? Visibility.Visible : Visibility.Collapsed;
            Panel_X.Visibility = currentStep >= 8 ? Visibility.Visible : Visibility.Collapsed;
            Panel_Y.Visibility = currentStep >= 9 ? Visibility.Visible : Visibility.Collapsed;
            Panel_Z.Visibility = currentStep >= 10 ? Visibility.Visible : Visibility.Collapsed;

            UserDetMain.IsReadOnly = currentStep > 1; Check_Delta.Visibility = currentStep > 1 ? Visibility.Visible : Visibility.Collapsed;
            UserDetX.IsReadOnly = currentStep > 3; Check_Dx.Visibility = currentStep > 3 ? Visibility.Visible : Visibility.Collapsed;
            UserDetY.IsReadOnly = currentStep > 5; Check_Dy.Visibility = currentStep > 5 ? Visibility.Visible : Visibility.Collapsed;
            UserDetZ.IsReadOnly = currentStep > 7; Check_Dz.Visibility = currentStep > 7 ? Visibility.Visible : Visibility.Collapsed;
            UserX.IsReadOnly = currentStep > 8; Check_X.Visibility = currentStep > 8 ? Visibility.Visible : Visibility.Collapsed;
            UserY.IsReadOnly = currentStep > 9; Check_Y.Visibility = currentStep > 9 ? Visibility.Visible : Visibility.Collapsed;
            UserZ.IsReadOnly = currentStep > 10; Check_Z.Visibility = currentStep > 10 ? Visibility.Visible : Visibility.Collapsed;

            Grid_Delta.Visibility = hard ? Visibility.Visible : Visibility.Collapsed;
            Grid_Dx.Visibility = (hard && currentStep >= 2) ? Visibility.Visible : Visibility.Collapsed;
            Grid_Dy.Visibility = (hard && currentStep >= 4) ? Visibility.Visible : Visibility.Collapsed;
            Grid_Dz.Visibility = (hard && currentStep >= 6) ? Visibility.Visible : Visibility.Collapsed;

            SetGridReadOnly(new TextBox[,] { { D_11, D_12, D_13 }, { D_21, D_22, D_23 }, { D_31, D_32, D_33 } }, currentStep > 0);
            SetGridReadOnly(new TextBox[,] { { Dx_11, Dx_12, Dx_13 }, { Dx_21, Dx_22, Dx_23 }, { Dx_31, Dx_32, Dx_33 } }, currentStep > 2);
            SetGridReadOnly(new TextBox[,] { { Dy_11, Dy_12, Dy_13 }, { Dy_21, Dy_22, Dy_23 }, { Dy_31, Dy_32, Dy_33 } }, currentStep > 4);
            SetGridReadOnly(new TextBox[,] { { Dz_11, Dz_12, Dz_13 }, { Dz_21, Dz_22, Dz_23 }, { Dz_31, Dz_32, Dz_33 } }, currentStep > 6);

            if (currentStep == 11)
            {
                CheckBtn.Visibility = Visibility.Collapsed;
                FeedbackText.Text = "🎉 Завдання виконано!";
                FeedbackText.Foreground = Brushes.Green;
                problemSolved = true;
            }
            else
            {
                CheckBtn.Visibility = Visibility.Visible;
                CheckBtn.Content = "✅ Перевірити поточний крок";
            }
        }
        private void SetGridReadOnly(TextBox[,] boxes, bool ro) { foreach (var b in boxes) b.IsReadOnly = ro; }

        //      ГЕНЕРАЦІЯ

        private void GenerateButton_Click(object sender, RoutedEventArgs e) => GenerateSystem();

        private void StartManual_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                matrixA[0, 0] = int.Parse(A11.Text); matrixA[0, 1] = int.Parse(A12.Text); matrixA[0, 2] = int.Parse(A13.Text); vectorB[0] = int.Parse(B1.Text);
                matrixA[1, 0] = int.Parse(A21.Text); matrixA[1, 1] = int.Parse(A22.Text); matrixA[1, 2] = int.Parse(A23.Text); vectorB[1] = int.Parse(B2.Text);
                matrixA[2, 0] = int.Parse(A31.Text); matrixA[2, 1] = int.Parse(A32.Text); matrixA[2, 2] = int.Parse(A33.Text); vectorB[2] = int.Parse(B3.Text);
                double det = CalculateDet(matrixA[0, 0], matrixA[0, 1], matrixA[0, 2], matrixA[1, 0], matrixA[1, 1], matrixA[1, 2], matrixA[2, 0], matrixA[2, 1], matrixA[2, 2]);
                if (System.Math.Abs(det) < 0.001) { MessageBox.Show("Δ=0. Метод Крамера не підходить.", "Помилка"); return; }
                InitializeGameSession(true);
            }
            catch { MessageBox.Show("Перевірте ввід.", "Помилка"); }
        }

        private void GenerateSystem()
        {
            int tx = random.Next(-5, 6), ty = random.Next(-5, 6), tz = random.Next(-5, 6);
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) matrixA[i, j] = random.Next(-5, 6);
            vectorB[0] = matrixA[0, 0] * tx + matrixA[0, 1] * ty + matrixA[0, 2] * tz;
            vectorB[1] = matrixA[1, 0] * tx + matrixA[1, 1] * ty + matrixA[1, 2] * tz;
            vectorB[2] = matrixA[2, 0] * tx + matrixA[2, 1] * ty + matrixA[2, 2] * tz;

            double det = CalculateDet(matrixA[0, 0], matrixA[0, 1], matrixA[0, 2], matrixA[1, 0], matrixA[1, 1], matrixA[1, 2], matrixA[2, 0], matrixA[2, 1], matrixA[2, 2]);
            if (System.Math.Abs(det) < 0.001) { GenerateSystem(); return; }

            A11.Text = matrixA[0, 0].ToString(); A12.Text = matrixA[0, 1].ToString(); A13.Text = matrixA[0, 2].ToString(); B1.Text = vectorB[0].ToString();
            A21.Text = matrixA[1, 0].ToString(); A22.Text = matrixA[1, 1].ToString(); A23.Text = matrixA[1, 2].ToString(); B2.Text = vectorB[1].ToString();
            A31.Text = matrixA[2, 0].ToString(); A32.Text = matrixA[2, 1].ToString(); A33.Text = matrixA[2, 2].ToString(); B3.Text = vectorB[2].ToString();

            InitializeGameSession(false);
        }

        private void InitializeGameSession(bool manual)
        {
            isManualGame = manual;
            ClearTrainerInputs();
            attemptsOnCurrentProblem = 0;
            problemSolved = false;

            currentStep = (HardModeCheck.IsChecked == true) ? 0 : 1;

            t_det = CalculateDet(matrixA[0, 0], matrixA[0, 1], matrixA[0, 2], matrixA[1, 0], matrixA[1, 1], matrixA[1, 2], matrixA[2, 0], matrixA[2, 1], matrixA[2, 2]);
            t_detX = CalculateDet(vectorB[0], matrixA[0, 1], matrixA[0, 2], vectorB[1], matrixA[1, 1], matrixA[1, 2], vectorB[2], matrixA[2, 1], matrixA[2, 2]);
            t_detY = CalculateDet(matrixA[0, 0], vectorB[0], matrixA[0, 2], matrixA[1, 0], vectorB[1], matrixA[1, 2], matrixA[2, 0], vectorB[2], matrixA[2, 2]);
            t_detZ = CalculateDet(matrixA[0, 0], matrixA[0, 1], vectorB[0], matrixA[1, 0], matrixA[1, 1], vectorB[1], matrixA[2, 0], matrixA[2, 1], vectorB[2]);
            t_x = t_detX / t_det; t_y = t_detY / t_det; t_z = t_detZ / t_det;

            trainerSolutionText = $"Δ={t_det}, Δx={t_detX}, Δy={t_detY}, Δz={t_detZ}\nКорені: ({t_x}; {t_y}; {t_z})";

            UpdateUIState();
            // ВИПРАВЛЕНО: isManual замінено на manual (параметр) або isManualGame
            FeedbackText.Text = isManualGame ? "Ручний режим. Крок 1: Знайдіть Δ." : "Завдання згенеровано. Крок 1: Знайдіть Δ.";
            FeedbackText.Foreground = Brushes.Black;
            ShowSolutionBtn.Visibility = Visibility.Collapsed;

            if (!manual)
            {
                _problemCount++;
                string sysStr = $"\n   {matrixA[0, 0]}x + {matrixA[0, 1]}y + {matrixA[0, 2]}z = {vectorB[0]}\n   {matrixA[1, 0]}x + {matrixA[1, 1]}y + {matrixA[1, 2]}z = {vectorB[1]}\n   {matrixA[2, 0]}x + {matrixA[2, 1]}y + {matrixA[2, 2]}z = {vectorB[2]}";
                _log.AppendLine($"\n--- Завдання №{_problemCount} ---{sysStr}");
            }
        }

        //      ПЕРЕВІРКА ВІДПОВІДЕЙ

        private void CheckAnswerButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentStep >= 11) return;
            if (problemSolved) return;

            bool hard = HardModeCheck.IsChecked == true;

            if (!hard && (currentStep == 0 || currentStep == 2 || currentStep == 4 || currentStep == 6))
            {
                currentStep++;
                CheckAnswerButton_Click(sender, e);
                return;
            }

            if (!ValidateCurrentStepInput()) return;

            ResetInputColors();
            attemptsOnCurrentProblem++;

            bool stepPassed = false;
            bool wasAutoFilled = false;
            string stepName = GetStepDescription(currentStep);
            string inputVal = "";
            string diagMsg = "";

            if (currentStep == 0 || currentStep == 2 || currentStep == 4 || currentStep == 6)
            {
                inputVal = "[Матриця]";
                stepPassed = HandleMatrixStep(currentStep, out wasAutoFilled);
            }
            else
            {
                TextBox tb = GetTargetBoxForScalarStep(currentStep);
                inputVal = tb?.Text ?? "";
                stepPassed = HandleScalarStep(currentStep, out diagMsg, out wasAutoFilled);
            }

            if (stepPassed)
            {
                double oldScore = currentScore;
                if (!wasAutoFilled) CalculateAndApplyScore(hard, (currentStep % 2 == 0) && hard);

                string scoreDiff = System.Math.Abs(currentScore - oldScore) > 0.01 ? $"Рейтинг: {oldScore:F0}% -> {currentScore:F0}%" : "";
                string status = wasAutoFilled ? "Автозаповнення (Помилка)" : "Правильно";
                _log.AppendLine($"{stepName}. Ввів {inputVal}. {status}. {scoreDiff}");

                currentStep++;
                attemptsOnCurrentProblem = 0;

                if (!hard && (currentStep == 0 || currentStep == 2 || currentStep == 4 || currentStep == 6))
                {
                    currentStep++;
                }

                if (currentStep == 11)
                {
                    problemSolved = true;
                    if (currentScore >= 95 && !certificateAwarded)
                    {
                        certificateAwarded = true;
                        ShowCertificate();
                        SaveCertificate();
                    }
                }

                if (!wasAutoFilled)
                {
                    FeedbackText.Text = "✅ Чудово! Наступний крок.";
                    FeedbackText.Foreground = Brushes.Green;
                }

                UpdateUIState();
            }
            else
            {
                double oldScore = currentScore;
                string msg = attemptsOnCurrentProblem == 2 ? diagMsg : "Неправильно";
                _log.AppendLine($"{stepName}. Ввів {inputVal}. {msg}.");
            }
        }

        private bool HandleMatrixStep(int step, out bool autoFilled)
        {
            autoFilled = false;
            TextBox[,] boxes; int[,] targetMatrix;
            if (step == 0) { boxes = new TextBox[,] { { D_11, D_12, D_13 }, { D_21, D_22, D_23 }, { D_31, D_32, D_33 } }; targetMatrix = matrixA; }
            else if (step == 2) { boxes = new TextBox[,] { { Dx_11, Dx_12, Dx_13 }, { Dx_21, Dx_22, Dx_23 }, { Dx_31, Dx_32, Dx_33 } }; targetMatrix = GetMatrixForDx(); }
            else if (step == 4) { boxes = new TextBox[,] { { Dy_11, Dy_12, Dy_13 }, { Dy_21, Dy_22, Dy_23 }, { Dy_31, Dy_32, Dy_33 } }; targetMatrix = GetMatrixForDy(); }
            else { boxes = new TextBox[,] { { Dz_11, Dz_12, Dz_13 }, { Dz_21, Dz_22, Dz_23 }, { Dz_31, Dz_32, Dz_33 } }; targetMatrix = GetMatrixForDz(); }

            bool allCorrect = true;
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                {
                    if (!CheckValueSilent(boxes[i, j], targetMatrix[i, j])) allCorrect = false;
                }

            if (allCorrect) return true;

            FeedbackText.Foreground = Brushes.Red;
            if (attemptsOnCurrentProblem == 1)
            {
                HighlightMatrix(boxes, Brushes.LightPink);
                FeedbackText.Text = "Ймовірний клас помилки: Помилка в заповненні матриці.";
            }
            else if (attemptsOnCurrentProblem == 2)
            {
                for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) boxes[i, j].Background = CheckValueSilent(boxes[i, j], targetMatrix[i, j]) ? Brushes.White : Brushes.LightPink;
                FeedbackText.Text = "Ймовірний клас помилки: Помилка в окремих комірках.";
            }
            else
            {
                FillMatrix(boxes, targetMatrix[0, 0], targetMatrix[0, 1], targetMatrix[0, 2], targetMatrix[1, 0], targetMatrix[1, 1], targetMatrix[1, 2], targetMatrix[2, 0], targetMatrix[2, 1], targetMatrix[2, 2]);
                FeedbackText.Text = "⚠️ Автозаповнення матриці (Штраф -10%).";
                if (!isManualGame) ApplyScoreChange(-10);
                autoFilled = true;
                return true;
            }
            return false;
        }

        private bool HandleScalarStep(int step, out string diagMsg, out bool autoFilled)
        {
            diagMsg = "";
            autoFilled = false;
            TextBox tb = GetTargetBoxForScalarStep(step);
            double correctVal = GetCorrectValForScalarStep(step);

            if (CheckValue(tb, correctVal)) return true;

            FeedbackText.Foreground = Brushes.Red;
            if (step == 1) diagMsg = DiagnoseDeterminantError(tb.Text, matrixA, t_det, "Δ");
            else if (step == 3) diagMsg = DiagnoseDeterminantError(tb.Text, GetMatrixForDx(), t_detX, "Δx");
            else if (step == 5) diagMsg = DiagnoseDeterminantError(tb.Text, GetMatrixForDy(), t_detY, "Δy");
            else if (step == 7) diagMsg = DiagnoseDeterminantError(tb.Text, GetMatrixForDz(), t_detZ, "Δz");
            else if (step >= 8) diagMsg = DiagnoseRootError(tb.Text, (step == 8 ? t_detX : (step == 9 ? t_detY : t_detZ)), t_det);

            if (string.IsNullOrEmpty(diagMsg)) diagMsg = "Ймовірний клас помилки: Арифметична похибка.";

            if (attemptsOnCurrentProblem == 1) FeedbackText.Text = "Неправильно. Спробуйте ще раз.";
            else if (attemptsOnCurrentProblem == 2) FeedbackText.Text = $"{diagMsg}";
            else
            {
                tb.Text = correctVal.ToString(); tb.Background = Brushes.LightYellow;
                FeedbackText.Text = "⚠️ Значення виправлено автоматично (Штраф -5%).";
                if (!isManualGame) ApplyScoreChange(-5);
                autoFilled = true;
                return true;
            }
            return false;
        }

        private bool ValidateCurrentStepInput()
        {
            if (currentStep % 2 != 0 || currentStep >= 8)
            {
                TextBox tb = GetTargetBoxForScalarStep(currentStep);
                if (tb != null && string.IsNullOrWhiteSpace(tb.Text)) { FeedbackText.Text = "Введіть значення."; return false; }
            }
            return true;
        }

        private void CalculateAndApplyScore(bool isHard, bool isMatrixStep)
        {
            if (isManualGame) return;
            double change = 0;
            if (isMatrixStep)
            {
                if (attemptsOnCurrentProblem == 1) change = 7;
                else if (attemptsOnCurrentProblem == 2) change = 3;
                else if (attemptsOnCurrentProblem == 3) change = -3;
            }
            else
            {
                if (attemptsOnCurrentProblem == 1) change = 5;
                else if (attemptsOnCurrentProblem == 2) change = 3;
                else if (attemptsOnCurrentProblem == 3) change = 1;
            }
            ApplyScoreChange(change);
        }

        //      ДІАГНОСТИКА

        private string DiagnoseDeterminantError(string userUrlStr, int[,] m, double correctVal, string context = "Δ")
        {
            if (!double.TryParse(userUrlStr, out double userVal)) return "Ймовірний клас помилки: Невірний формат даних";
            if (System.Math.Abs(userVal + correctVal) < 0.001 && System.Math.Abs(userVal) > 0.1) return "Ймовірний клас помилки: Втрата знаку";
            double mainDiag = (m[0, 0] * m[1, 1] * m[2, 2]) + (m[0, 1] * m[1, 2] * m[2, 0]) + (m[0, 2] * m[1, 0] * m[2, 1]);
            double antiDiag = (m[0, 2] * m[1, 1] * m[2, 0]) + (m[0, 0] * m[1, 2] * m[2, 1]) + (m[0, 1] * m[1, 0] * m[2, 2]);
            if (System.Math.Abs(userVal - (mainDiag + antiDiag)) < 0.001) return "Ймовірний клас помилки: Формула Саррюса (додавання замість віднімання).";

            if (context == "Δx" && System.Math.Abs(userVal - t_detY) < 0.001) return "Ймовірний клас помилки: Плутанина змінних (введено Δy).";
            if (context == "Δx" && System.Math.Abs(userVal - t_detZ) < 0.001) return "Ймовірний клас помилки: Плутанина змінних (введено Δz).";
            if (context == "Δy" && System.Math.Abs(userVal - t_detX) < 0.001) return "Ймовірний клас помилки: Плутанина змінних (введено Δx).";
            return "Невідомий клас помилки";
        }

        private string DiagnoseRootError(string userStr, double num, double den)
        {
            if (!double.TryParse(userStr, out double val)) return "Ймовірний клас помилки: Невірний формат даних";
            if (System.Math.Abs(num) > 0.001 && System.Math.Abs(val - (den / num)) < 0.001) return "Ймовірний клас помилки: Зворотне ділення";
            return "Невідомий клас помилки";
        }

        //      РЕЙТИНГ І СЕРТИФІКАТ

        private void ApplyScoreChange(double change)
        {
            if (isManualGame) return;
            currentScore += change;
            if (currentScore < 0) currentScore = 0;
            if (currentScore > 100) currentScore = 100;
            UpdateScoreUI();
        }

        private void UpdateScoreUI()
        {
            if (ScoreProgress == null) return;
            ScoreProgress.Value = currentScore;
            ScoreText.Text = currentScore.ToString("F0") + "%";
            if (currentScore < 40) ScoreProgress.Foreground = Brushes.Red;
            else if (currentScore < 70) ScoreProgress.Foreground = Brushes.Orange;
            else ScoreProgress.Foreground = Brushes.Green;
        }

        private void ShowCertificate()
        {
            if (CertNameText != null) CertNameText.Text = _userName;
            if (CertScoreText != null) CertScoreText.Text = $"Рейтинг: {currentScore:F0}%";
            if (CertDateText != null) CertDateText.Text = $"Дата: {DateTime.Now:dd.MM.yyyy}";
            if (CertificateOverlay != null) CertificateOverlay.Visibility = Visibility.Visible;
        }

        private void SaveCertificate()
        {
            try
            {
                var rootBorder = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(255, 215, 0)), BorderThickness = new Thickness(20), CornerRadius = new CornerRadius(40), Width = 1600, Height = 1200 };
                var grid = new Grid(); rootBorder.Child = grid;
                var stackPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                grid.Children.Add(stackPanel);

                stackPanel.Children.Add(new TextBlock { Text = "🏆", FontSize = 150, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 40) });
                stackPanel.Children.Add(new TextBlock { Text = "СЕРТИФІКАТ", FontSize = 100, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(255, 215, 0)), HorizontalAlignment = HorizontalAlignment.Center, FontFamily = new FontFamily("Times New Roman") });
                stackPanel.Children.Add(new TextBlock { Text = "ПРО УСПІШНЕ ЗАВЕРШЕННЯ КУРСУ", FontSize = 40, Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 60) });
                stackPanel.Children.Add(new TextBlock { Text = "Цим засвідчується, що", FontSize = 32, HorizontalAlignment = HorizontalAlignment.Center });
                stackPanel.Children.Add(new TextBlock { Text = _userName, FontSize = 80, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(21, 101, 192)), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 30, 0, 30), TextDecorations = TextDecorations.Underline });
                stackPanel.Children.Add(new TextBlock { Text = "продемонстрував(ла) відмінні знання методу Крамера", FontSize = 32, HorizontalAlignment = HorizontalAlignment.Center });
                stackPanel.Children.Add(new TextBlock { Text = $"Рейтинг: {currentScore:F0}%", FontSize = 50, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(76, 175, 80)), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 50, 0, 0) });
                stackPanel.Children.Add(new TextBlock { Text = $"Дата: {DateTime.Now:dd.MM.yyyy}", FontSize = 28, Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 30, 0, 0) });

                string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                AddImageToGrid(grid, "logo.png", 200, VerticalAlignment.Top, HorizontalAlignment.Left, new Thickness(60, 60, 0, 0), imagesDir);
                AddImageToGrid(grid, "logo_right.png", 200, VerticalAlignment.Top, HorizontalAlignment.Right, new Thickness(0, 60, 60, 0), imagesDir);

                Grid footerGrid = new Grid { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(50, 0, 50, 50) };
                footerGrid.ColumnDefinitions.Add(new ColumnDefinition()); footerGrid.ColumnDefinitions.Add(new ColumnDefinition());
                grid.Children.Add(footerGrid);

                StackPanel leftSign = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
                leftSign.Children.Add(new TextBlock { Text = "Завідувач кафедри інженерії програмного забезпечення №603,\nлауреат Державної премії України, д.т.н., \nпрофесор Туркін І.Б.", FontSize = 18, TextWrapping = TextWrapping.Wrap, MaxWidth = 500, TextAlignment = TextAlignment.Center });
                AddImageToStack(leftSign, "sign_turkin.png", 150, imagesDir); Grid.SetColumn(leftSign, 0); footerGrid.Children.Add(leftSign);

                StackPanel rightSign = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
                rightSign.Children.Add(new TextBlock { Text = "Професор кафедри 603\nд.т.н. професор Чухрай А.Г.", FontSize = 18, TextWrapping = TextWrapping.Wrap, MaxWidth = 500, TextAlignment = TextAlignment.Center });
                AddImageToStack(rightSign, "sign_chukhray.png", 150, imagesDir); Grid.SetColumn(rightSign, 1); footerGrid.Children.Add(rightSign);

                Size size = new Size(1600, 1200); rootBorder.Measure(size); rootBorder.Arrange(new Rect(size)); rootBorder.UpdateLayout();
                RenderTargetBitmap renderBitmap = new RenderTargetBitmap(1600, 1200, 96, 96, PixelFormats.Pbgra32); renderBitmap.Render(rootBorder);
                JpegBitmapEncoder encoder = new JpegBitmapEncoder(); encoder.QualityLevel = 100; encoder.Frames.Add(BitmapFrame.Create(renderBitmap));
                string certFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Certificates");
                if (!Directory.Exists(certFolder)) Directory.CreateDirectory(certFolder);
                string safeName = string.Join("_", _userName.Split(Path.GetInvalidFileNameChars()));
                string file = Path.Combine(certFolder, $"{safeName}_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.jpg");
                using (FileStream stream = new FileStream(file, FileMode.Create)) { encoder.Save(stream); }
                MessageBox.Show($"Сертифікат збережено: {file}");
            }
            catch (Exception ex) { MessageBox.Show("Помилка збереження сертифіката: " + ex.Message); }
        }

        private void AddImageToGrid(Grid g, string filename, double width, VerticalAlignment va, HorizontalAlignment ha, Thickness margin, string folder)
        {
            try { string path = Path.Combine(folder, filename); if (File.Exists(path)) { BitmapImage bmp = new BitmapImage(); bmp.BeginInit(); bmp.UriSource = new Uri(path); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.EndInit(); g.Children.Add(new Image { Source = bmp, Width = width, VerticalAlignment = va, HorizontalAlignment = ha, Margin = margin }); } } catch { }
        }
        private void AddImageToStack(StackPanel s, string filename, double width, string folder)
        {
            try { string path = Path.Combine(folder, filename); if (File.Exists(path)) { BitmapImage bmp = new BitmapImage(); bmp.BeginInit(); bmp.UriSource = new Uri(path); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.EndInit(); s.Children.Add(new Image { Source = bmp, Width = width, Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Center }); } } catch { }
        }
        private void CloseCertificate_Click(object sender, RoutedEventArgs e) => CertificateOverlay.Visibility = Visibility.Collapsed;

        //      КАЛЬКУЛЯТОР (З АНТИ-ЧІТОМ)
        private void Solver_GenerateClick(object sender, RoutedEventArgs e)
        {
            int tx = random.Next(-5, 6), ty = random.Next(-5, 6), tz = random.Next(-5, 6);
            int[,] ta = new int[3, 3];
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) ta[i, j] = random.Next(-9, 10);
            int[] tb = new int[3];
            tb[0] = ta[0, 0] * tx + ta[0, 1] * ty + ta[0, 2] * tz; tb[1] = ta[1, 0] * tx + ta[1, 1] * ty + ta[1, 2] * tz; tb[2] = ta[2, 0] * tx + ta[2, 1] * ty + ta[2, 2] * tz;
            if (System.Math.Abs(CalculateDet(ta[0, 0], ta[0, 1], ta[0, 2], ta[1, 0], ta[1, 1], ta[1, 2], ta[2, 0], ta[2, 1], ta[2, 2])) < 0.001) { Solver_GenerateClick(sender, e); return; }
            S_A11.Text = ta[0, 0].ToString(); S_A12.Text = ta[0, 1].ToString(); S_A13.Text = ta[0, 2].ToString(); S_B1.Text = tb[0].ToString();
            S_A21.Text = ta[1, 0].ToString(); S_A22.Text = ta[1, 1].ToString(); S_A23.Text = ta[1, 2].ToString(); S_B2.Text = tb[1].ToString();
            S_A31.Text = ta[2, 0].ToString(); S_A32.Text = ta[2, 1].ToString(); S_A33.Text = ta[2, 2].ToString(); S_B3.Text = tb[2].ToString();
            SolverOutput.Text = "Система згенерована! Натисніть 'Вирішити'.";
        }

        private void Solver_SolveClick(object sender, RoutedEventArgs e)
        {
            try
            {
                double a11 = double.Parse(S_A11.Text), a12 = double.Parse(S_A12.Text), a13 = double.Parse(S_A13.Text), b1 = double.Parse(S_B1.Text);
                double a21 = double.Parse(S_A21.Text), a22 = double.Parse(S_A22.Text), a23 = double.Parse(S_A23.Text), b2 = double.Parse(S_B2.Text);
                double a31 = double.Parse(S_A31.Text), a32 = double.Parse(S_A32.Text), a33 = double.Parse(S_A33.Text), b3 = double.Parse(S_B3.Text);

                bool isCheating =
                    System.Math.Abs(a11 - matrixA[0, 0]) < 0.001 && System.Math.Abs(a12 - matrixA[0, 1]) < 0.001 && System.Math.Abs(a13 - matrixA[0, 2]) < 0.001 && System.Math.Abs(b1 - vectorB[0]) < 0.001 &&
                    System.Math.Abs(a21 - matrixA[1, 0]) < 0.001 && System.Math.Abs(a22 - matrixA[1, 1]) < 0.001 && System.Math.Abs(a23 - matrixA[1, 2]) < 0.001 && System.Math.Abs(b2 - vectorB[1]) < 0.001 &&
                    System.Math.Abs(a31 - matrixA[2, 0]) < 0.001 && System.Math.Abs(a32 - matrixA[2, 1]) < 0.001 && System.Math.Abs(a33 - matrixA[2, 2]) < 0.001 && System.Math.Abs(b3 - vectorB[2]) < 0.001;

                if (isCheating && !isManualGame && !problemSolved)
                {
                    MessageBox.Show("Анти-чіт: Ви не можете використовувати калькулятор для вирішення активного завдання!", "Увага");
                    _log.AppendLine($"[Калькулятор] Спроба використати для активного завдання (Заблоковано).");
                    return;
                }

                string sysStr = $"\n   {a11}x + {a12}y + {a13}z = {b1}\n   {a21}x + {a22}y + {a23}z = {b2}\n   {a31}x + {a32}y + {a33}z = {b3}";
                _log.AppendLine($"[Калькулятор] Вирішено систему:{sysStr}");

                double d = CalculateDet(a11, a12, a13, a21, a22, a23, a31, a32, a33);
                string res = $"Δ = {d}\n\n{GetDeterminantCalculationString("Δ", a11, a12, a13, a21, a22, a23, a31, a32, a33)}\n\n";
                if (System.Math.Abs(d) < 0.001) { SolverOutput.Text = res + "Δ=0!"; return; }
                double dx = CalculateDet(b1, a12, a13, b2, a22, a23, b3, a32, a33), dy = CalculateDet(a11, b1, a13, a21, b2, a23, a31, b3, a33), dz = CalculateDet(a11, a12, b1, a21, a22, b2, a31, a32, b3);
                res += $"{GetDeterminantCalculationString("Δx", b1, a12, a13, b2, a22, a23, b3, a32, a33)}\n\n{GetDeterminantCalculationString("Δy", a11, b1, a13, a21, b2, a23, a31, b3, a33)}\n\n{GetDeterminantCalculationString("Δz", a11, a12, b1, a21, a22, b2, a31, a32, b3)}\n\n";
                res += $"x={dx / d:F2}, y={dy / d:F2}, z={dz / d:F2}";
                SolverOutput.Text = res;
            }
            catch { SolverOutput.Text = "Помилка вводу."; }
        }
        private string GetDeterminantCalculationString(string n, double a1, double a2, double a3, double b1, double b2, double b3, double c1, double c2, double c3)
        {
            double val = a1 * (b2 * c3 - b3 * c2) - a2 * (b1 * c3 - b3 * c1) + a3 * (b1 * c2 - b2 * c1);
            return $"{n} = {a1}({b2}*{c3}-({b3}*{c2})) - {a2}({b1}*{c3}-({b3}*{c1})) + {a3}({b1}*{c2}-({b2}*{c1})) = {val}";
        }

        private double CalculateDet(double a, double b, double c, double d, double e, double f, double g, double h, double i) => a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g);
        private bool CheckValue(TextBox b, double v) { if (double.TryParse(b.Text, out double d) && System.Math.Abs(d - v) < 0.01) { b.Background = Brushes.LightGreen; return true; } b.Background = Brushes.LightPink; return false; }
        private bool CheckValueSilent(TextBox b, double v) { return double.TryParse(b.Text, out double d) && System.Math.Abs(d - v) < 0.01; }
        private void HighlightMatrix(TextBox[,] b, Brush c) { foreach (var x in b) x.Background = c; }
        private void FillMatrix(TextBox[,] b, double a1, double a2, double a3, double b1, double b2, double b3, double c1, double c2, double c3) { b[0, 0].Text = a1.ToString(); b[0, 1].Text = a2.ToString(); b[0, 2].Text = a3.ToString(); b[1, 0].Text = b1.ToString(); b[1, 1].Text = b2.ToString(); b[1, 2].Text = b3.ToString(); b[2, 0].Text = c1.ToString(); b[2, 1].Text = c2.ToString(); b[2, 2].Text = c3.ToString(); foreach (var x in b) x.Background = Brushes.LightYellow; }
        private void ClearTrainerInputs() { foreach (var tb in new[] { UserDetMain, UserDetX, UserDetY, UserDetZ, UserX, UserY, UserZ }) { if (tb != null) { tb.Text = ""; tb.Background = Brushes.White; } } ClearMatrixGrid(new TextBox[,] { { D_11, D_12, D_13 }, { D_21, D_22, D_23 }, { D_31, D_32, D_33 } }); ClearMatrixGrid(new TextBox[,] { { Dx_11, Dx_12, Dx_13 }, { Dx_21, Dx_22, Dx_23 }, { Dx_31, Dx_32, Dx_33 } }); ClearMatrixGrid(new TextBox[,] { { Dy_11, Dy_12, Dy_13 }, { Dy_21, Dy_22, Dy_23 }, { Dy_31, Dy_32, Dy_33 } }); ClearMatrixGrid(new TextBox[,] { { Dz_11, Dz_12, Dz_13 }, { Dz_21, Dz_22, Dz_23 }, { Dz_31, Dz_32, Dz_33 } }); }
        private void ClearMatrixGrid(TextBox[,] b) { if (b[0, 0] == null) return; foreach (var x in b) { x.Text = ""; x.Background = Brushes.White; } }
        private void ResetInputColors() { UserDetMain.Background = Brushes.White; UserDetX.Background = Brushes.White; UserDetY.Background = Brushes.White; UserDetZ.Background = Brushes.White; UserX.Background = Brushes.White; UserY.Background = Brushes.White; UserZ.Background = Brushes.White; }
        private int[,] GetMatrixForDx() => new int[,] { { vectorB[0], matrixA[0, 1], matrixA[0, 2] }, { vectorB[1], matrixA[1, 1], matrixA[1, 2] }, { vectorB[2], matrixA[2, 1], matrixA[2, 2] } };
        private int[,] GetMatrixForDy() => new int[,] { { matrixA[0, 0], vectorB[0], matrixA[0, 2] }, { matrixA[1, 0], vectorB[1], matrixA[1, 2] }, { matrixA[2, 0], vectorB[2], matrixA[2, 2] } };
        private int[,] GetMatrixForDz() => new int[,] { { matrixA[0, 0], matrixA[0, 1], vectorB[0] }, { matrixA[1, 0], matrixA[1, 1], vectorB[1] }, { matrixA[2, 0], matrixA[2, 1], vectorB[2] } };
        private void ShowSolutionButton_Click(object sender, RoutedEventArgs e) { FeedbackText.Text = trainerSolutionText; if (HardModeCheck.IsChecked == true) { FillMatrix(new TextBox[,] { { D_11, D_12, D_13 }, { D_21, D_22, D_23 }, { D_31, D_32, D_33 } }, matrixA[0, 0], matrixA[0, 1], matrixA[0, 2], matrixA[1, 0], matrixA[1, 1], matrixA[1, 2], matrixA[2, 0], matrixA[2, 1], matrixA[2, 2]); /* ... others ... */ } }
        private string GetStepDescription(int s) => $"Step {s}";
        private TextBox? GetTargetBoxForScalarStep(int s) { switch (s) { case 1: return UserDetMain; case 3: return UserDetX; case 5: return UserDetY; case 7: return UserDetZ; case 8: return UserX; case 9: return UserY; case 10: return UserZ; default: return null; } }
        private double GetCorrectValForScalarStep(int s) { switch (s) { case 1: return t_det; case 3: return t_detX; case 5: return t_detY; case 7: return t_detZ; case 8: return t_x; case 9: return t_y; case 10: return t_z; default: return 0; } }
    }
}