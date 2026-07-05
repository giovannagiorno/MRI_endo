using EndometriosisClient.Models;
using EndometriosisClient.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace EndometriosisClient
{
    public partial class StudyListWindow : Window
    {
        private readonly DatabaseService _databaseService;
        private readonly AppUser _currentUser;
        private List<StudyListItem> _allStudies = new();

        public StudyListWindow(AppUser currentUser)
        {
            InitializeComponent();

            _currentUser = currentUser;
            _databaseService = new DatabaseService();

            LoadStudies();
        }

        private void LoadStudies()
        {
            _allStudies = _databaseService.GetStudyListItems(_currentUser)
                .OrderByDescending(study => study.UploadDate)
                .ToList();

            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (StudiesDataGrid == null || CountTextBlock == null)
                return;

            string searchText = SearchTextBox?.Text.Trim() ?? string.Empty;
            string selectedStatus = string.Empty;

            if (StatusFilterComboBox?.SelectedItem is ComboBoxItem selectedItem)
                selectedStatus = selectedItem.Tag?.ToString() ?? string.Empty;

            IEnumerable<StudyListItem> filteredStudies = _allStudies;

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filteredStudies = filteredStudies.Where(study =>
                    ContainsIgnoreCase(study.PatientName, searchText) ||
                    ContainsIgnoreCase(study.FileName, searchText) ||
                    ContainsIgnoreCase(study.Conclusion, searchText) ||
                    study.StudyId.ToString().Contains(searchText));
            }

            if (!string.IsNullOrWhiteSpace(selectedStatus))
            {
                filteredStudies = filteredStudies.Where(study =>
                    string.Equals(study.Status, selectedStatus, StringComparison.OrdinalIgnoreCase));
            }

            var result = filteredStudies.ToList();
            StudiesDataGrid.ItemsSource = result;
            CountTextBlock.Text = GetCountText(result.Count);
        }

        private static bool ContainsIgnoreCase(string value, string searchText)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   value.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string GetCountText(int count)
        {
            int lastTwoDigits = count % 100;
            int lastDigit = count % 10;

            string word;

            if (lastTwoDigits is >= 11 and <= 14)
                word = "исследований";
            else if (lastDigit == 1)
                word = "исследование";
            else if (lastDigit is >= 2 and <= 4)
                word = "исследования";
            else
                word = "исследований";

            return $"Всего: {count} {word}";
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void StatusFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadStudies();
        }

        private void OpenResultButton_Click(object sender, RoutedEventArgs e)
        {
            OpenSelectedResult();
        }

        private void StudiesDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (StudiesDataGrid.SelectedItem is StudyListItem)
                OpenSelectedResult();
        }

        private void OpenSelectedResult()
        {
            if (StudiesDataGrid.SelectedItem is not StudyListItem selectedStudy)
            {
                MessageBox.Show(
                    "Выберите исследование из списка.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(selectedStudy.ResultPath) ||
                !File.Exists(selectedStudy.ResultPath))
            {
                MessageBox.Show(
                    "Для этого исследования результат сегментации отсутствует.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(selectedStudy.PreviewImagePath) ||
                !File.Exists(selectedStudy.PreviewImagePath))
            {
                MessageBox.Show(
                    "Для этого исследования не найдено сохранённое МРТ-превью. " +
                    "Повторите сегментацию для этого исследования.",
                    "Превью отсутствует",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var resultWindow = new ResultWindow(
                selectedStudy.PatientName,
                selectedStudy.Age,
                selectedStudy.FileName,
                selectedStudy.Conclusion,
                selectedStudy.PreviewImagePath,
                selectedStudy.ResultPath)
            {
                Owner = this
            };

            resultWindow.ShowDialog();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (StudiesDataGrid.SelectedItem is not StudyListItem selectedStudy)
            {
                MessageBox.Show(
                    "Выберите исследование, которое необходимо удалить.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            MessageBoxResult confirmation = MessageBox.Show(
                $"Удалить исследование №{selectedStudy.StudyId} пациента " +
                $"«{selectedStudy.PatientName}»?\n\nОтменить это действие будет невозможно.",
                "Удаление исследования",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirmation != MessageBoxResult.Yes)
                return;

            try
            {
                bool deleted = _databaseService.DeleteStudy(selectedStudy.StudyId);

                if (!deleted)
                {
                    MessageBox.Show(
                        "Исследование не найдено. Возможно, оно уже было удалено.",
                        "Информация",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    LoadStudies();
                    return;
                }

                TryDeleteFile(selectedStudy.MriFilePath);
                TryDeleteFile(selectedStudy.PreviewImagePath);
                TryDeleteFile(selectedStudy.ResultPath);

                LoadStudies();

                MessageBox.Show(
                    "Исследование успешно удалено.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось удалить исследование:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private static void TryDeleteFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return;

            try
            {
                File.Delete(filePath);
            }
            catch
            {
                // Запись из базы уже удалена. Не прерываем работу окна,
                // если отдельный файл оказался занят или недоступен.
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class StatusTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string status = value?.ToString()?.Trim().ToLowerInvariant() ?? string.Empty;

            return status switch
            {
                "processed" => "Обработано",
                "completed" => "Завершено",
                "processing" => "Обработка",
                "demo" => "Демонстрация",
                "error" => "Ошибка",
                "нет результата" => "Нет результата",
                _ => string.IsNullOrWhiteSpace(status) ? "Неизвестно" : value.ToString()
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class StatusBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string status = value?.ToString()?.Trim().ToLowerInvariant() ?? string.Empty;

            return status switch
            {
                "processed" or "completed" => new SolidColorBrush(Color.FromRgb(239, 248, 240)),
                "processing" => new SolidColorBrush(Color.FromRgb(255, 244, 232)),
                "demo" => new SolidColorBrush(Color.FromRgb(239, 244, 253)),
                "error" => new SolidColorBrush(Color.FromRgb(255, 237, 241)),
                _ => new SolidColorBrush(Color.FromRgb(245, 242, 243))
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class StatusForegroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string status = value?.ToString()?.Trim().ToLowerInvariant() ?? string.Empty;

            return status switch
            {
                "processed" or "completed" => new SolidColorBrush(Color.FromRgb(92, 145, 95)),
                "processing" => new SolidColorBrush(Color.FromRgb(224, 133, 63)),
                "demo" => new SolidColorBrush(Color.FromRgb(91, 126, 181)),
                "error" => new SolidColorBrush(Color.FromRgb(204, 79, 105)),
                _ => new SolidColorBrush(Color.FromRgb(139, 121, 129))
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
