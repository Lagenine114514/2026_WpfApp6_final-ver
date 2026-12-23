using LiveCharts;
using LiveCharts.Defaults;
using LiveCharts.Wpf;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace _2026_WpfApp6
{
    public partial class MainWindow : Window
    {
        private readonly HttpClient httpClient = new HttpClient();

        private readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        private List<TourismData> tourismDataList = new List<TourismData>();
        private ICollectionView? dataView;
        private string selectedChartType = "Column";

        private readonly Dictionary<string, string> fieldNames = new Dictionary<string, string>
        {
            { "TotalVisitors", "總遊客人次" },
            { "PaidVisitors", "購票遊客人次" },
            { "FreeVisitors", "免費遊客人次" },
            { "HolidayVisitors", "假日遊客人次" },
            { "WeekdayVisitors", "非假日遊客人次" },
            { "TicketIncome", "門票收入" },
            { "LastYearVisitors", "上年同月遊客人數" },
            { "GrowthRate", "去年同期成長率" }
        };

        public MainWindow()
        {
            InitializeComponent();
            CreateFieldCheckBoxes();
            StatusTextBlock.Text = "準備就緒，請載入觀光資料。";
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            string filePath = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "data.json");

            if (File.Exists(filePath))
            {
                await LoadLocalJsonAsync(filePath);
            }
        }

        private void CreateFieldCheckBoxes()
        {
            FieldWrapPanel.Children.Clear();

            foreach (var field in fieldNames)
            {
                CheckBox checkBox = new CheckBox
                {
                    Content = field.Value,
                    Tag = field.Key,
                    Margin = new Thickness(8),
                    IsChecked = field.Key == "TotalVisitors"
                };

                checkBox.Checked += FieldCheckBox_Changed;
                checkBox.Unchecked += FieldCheckBox_Changed;

                FieldWrapPanel.Children.Add(checkBox);
            }
        }

        private async void LoadUrlButton_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(url))
            {
                MessageBox.Show("請輸入 JSON 資料網址。");
                return;
            }

            try
            {
                StatusTextBlock.Text = "正在讀取網路資料...";

                string json = await httpClient.GetStringAsync(url);

                List<TourismData>? data =
                    JsonSerializer.Deserialize<List<TourismData>>(json, jsonOptions);

                if (data == null || data.Count == 0)
                    throw new Exception("沒有讀取到有效資料。");

                DisplayData(data, "網路 JSON 資料");
                StatusTextBlock.Text = $"網路資料讀取完成，共 {data.Count} 筆。";
            }
            catch (Exception ex)
            {
                MessageBox.Show("讀取網址失敗：\n" + ex.Message);
                StatusTextBlock.Text = "網路資料讀取失敗。";
            }
        }

        private async void OpenFileButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "選擇臺南觀光 JSON 資料",
                Filter = "JSON 檔案 (*.json)|*.json|所有檔案 (*.*)|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                await LoadLocalJsonAsync(dialog.FileName);
            }
        }

        private async Task LoadLocalJsonAsync(string filePath)
        {
            try
            {
                StatusTextBlock.Text = "正在讀取 JSON 檔案...";

                string json = await File.ReadAllTextAsync(filePath);

                List<TourismData>? data =
                    JsonSerializer.Deserialize<List<TourismData>>(json, jsonOptions);

                if (data == null || data.Count == 0)
                    throw new Exception("JSON 檔案沒有有效資料。");

                DisplayData(data, System.IO.Path.GetFileName(filePath));
                StatusTextBlock.Text = $"資料讀取完成，共 {data.Count} 筆。";
            }
            catch (Exception ex)
            {
                MessageBox.Show("讀取檔案失敗：\n" + ex.Message);
                StatusTextBlock.Text = "本機資料讀取失敗。";
            }
        }

        private void DisplayData(List<TourismData> data, string source)
        {
            tourismDataList = data;

            foreach (var item in tourismDataList)
                item.IsSelected = false;

            dataView = CollectionViewSource.GetDefaultView(tourismDataList);
            dataView.Filter = FilterData;

            TourismDataGrid.ItemsSource = dataView;

            SourceText.Text = source;

            UpdateStatistics();
            UpdateRecordCount();
            UpdateChart();
            UpdateRanking();
            UpdateHolidayChart();
            DrawTourismMap();
        }

        private void UpdateStatistics()
        {
            double totalVisitors = tourismDataList.Sum(x => x.TotalVisitors);
            double totalIncome = tourismDataList.Sum(
                x => TourismData.GetNumber(x.TicketIncome));

            double lastYearTotal = tourismDataList.Sum(
                x => TourismData.GetNumber(x.LastYearVisitors));

            PlaceCountText.Text = $"{tourismDataList.Count} 個";
            VisitorCountText.Text = $"{totalVisitors:N0} 人次";
            IncomeText.Text = $"{totalIncome:N0} 元";

            if (lastYearTotal <= 0)
            {
                GrowthSummaryText.Text = "缺少去年同期資料，無法計算整體成長率。";
            }
            else
            {
                double growth = (totalVisitors - lastYearTotal) /
                                lastYearTotal * 100;

                string direction = growth >= 0 ? "增加" : "減少";

                GrowthSummaryText.Text =
                    $"今年同期遊客人次比去年{direction} {Math.Abs(growth):F2}%。";
            }
        }

        private void UpdateChart()
        {
            if (tourismDataList.Count == 0)
            {
                TourismChart.Series = new SeriesCollection();
                return;
            }

            var selectedFields = FieldWrapPanel.Children
                .OfType<CheckBox>()
                .Where(x => x.IsChecked == true)
                .ToList();

            SeriesCollection seriesCollection = new SeriesCollection();

            foreach (var checkBox in selectedFields)
            {
                string key = checkBox.Tag?.ToString() ?? "";
                string title = checkBox.Content?.ToString() ?? "";

                if (selectedChartType == "Scatter")
                {
                    var points = new ChartValues<ObservablePoint>();

                    for (int i = 0; i < tourismDataList.Count; i++)
                    {
                        points.Add(new ObservablePoint(
                            i, tourismDataList[i].GetNumericValue(key)));
                    }

                    seriesCollection.Add(new ScatterSeries
                    {
                        Title = title,
                        Values = points
                    });
                }
                else
                {
                    var values = new ChartValues<double>(
                        tourismDataList.Select(x => x.GetNumericValue(key)));

                    if (selectedChartType == "StackedColumn")
                    {
                        seriesCollection.Add(new StackedColumnSeries
                        {
                            Title = title,
                            Values = values
                        });
                    }
                    else if (selectedChartType == "Line")
                    {
                        seriesCollection.Add(new LineSeries
                        {
                            Title = title,
                            Values = values,
                            PointGeometrySize = 5
                        });
                    }
                    else
                    {
                        seriesCollection.Add(new ColumnSeries
                        {
                            Title = title,
                            Values = values
                        });
                    }
                }
            }

            TourismChart.AxisX[0].Labels =
                tourismDataList.Select(x => x.PlaceName).ToList();

            TourismChart.Series = seriesCollection;
        }

        private void ChartTypeRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton radio &&
                radio.Tag is string chartType)
            {
                selectedChartType = chartType;

                if (TourismChart != null)
                    UpdateChart();
            }
        }

        private void FieldCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (TourismChart != null)
                UpdateChart();
        }

        private void UpdateRanking()
        {
            if (tourismDataList.Count == 0)
            {
                RankingListView.ItemsSource = null;
                return;
            }

            bool byIncome = RankingComboBox.SelectedIndex == 1;

            var ranking = tourismDataList
                .OrderByDescending(x => byIncome
                    ? TourismData.GetNumber(x.TicketIncome)
                    : x.TotalVisitors)
                .Take(5)
                .Select((item, index) => new
                {
                    Rank = $"第 {index + 1} 名",
                    Name = item.PlaceName,
                    Value = byIncome
                        ? $"{TourismData.GetNumber(item.TicketIncome):N0} 元"
                        : $"{item.TotalVisitors:N0} 人次",
                    Growth = $"{item.GrowthRate:+0.00;-0.00;0.00}%"
                })
                .ToList();

            RankingListView.ItemsSource = ranking;
        }

        private void RankingComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (RankingListView != null)
                UpdateRanking();
        }

        private void UpdateHolidayChart()
        {
            if (tourismDataList.Count == 0)
            {
                HolidayChart.Series = new SeriesCollection();
                return;
            }

            HolidayChart.AxisX[0].Labels =
                tourismDataList.Select(x => x.PlaceName).ToList();

            HolidayChart.Series = new SeriesCollection
            {
                new ColumnSeries
                {
                    Title = "假日遊客",
                    Values = new ChartValues<double>(
                        tourismDataList.Select(x =>
                            TourismData.GetNumber(x.HolidayVisitors)))
                },
                new ColumnSeries
                {
                    Title = "非假日遊客",
                    Values = new ChartValues<double>(
                        tourismDataList.Select(x =>
                            TourismData.GetNumber(x.WeekdayVisitors)))
                }
            };
        }

        private bool FilterData(object item)
        {
            if (item is not TourismData data)
                return false;

            string keyword = SearchTextBox.Text.Trim();

            if (!string.IsNullOrWhiteSpace(keyword) &&
                !data.PlaceName.Contains(keyword))
                return false;

            double minimum = 0;

            double.TryParse(MinimumVisitorsTextBox.Text,
                NumberStyles.Any, CultureInfo.InvariantCulture,
                out minimum);

            if (data.TotalVisitors < minimum)
                return false;

            if (VisitorFilterComboBox.SelectedIndex == 1 &&
                TourismData.GetNumber(data.PaidVisitors) <= 0)
                return false;

            if (VisitorFilterComboBox.SelectedIndex == 2 &&
                TourismData.GetNumber(data.FreeVisitors) <= 0)
                return false;

            return true;
        }

        private void FilterTextChanged(object sender, TextChangedEventArgs e)
        {
            if (dataView == null)
                return;

            dataView.Refresh();
            UpdateRecordCount();
        }

        private void FilterSelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (dataView == null)
                return;

            dataView.Refresh();
            UpdateRecordCount();
        }

        private void SortComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (dataView == null || SortComboBox.SelectedIndex < 0)
                return;

            dataView.SortDescriptions.Clear();

            switch (SortComboBox.SelectedIndex)
            {
                case 0:
                    dataView.SortDescriptions.Add(
                        new SortDescription("TotalVisitors",
                            ListSortDirection.Descending));
                    break;

                case 1:
                    dataView.SortDescriptions.Add(
                        new SortDescription("TicketIncome",
                            ListSortDirection.Descending));
                    break;

                case 2:
                    dataView.SortDescriptions.Add(
                        new SortDescription("PlaceName",
                            ListSortDirection.Ascending));
                    break;

                case 3:
                    dataView.SortDescriptions.Add(
                        new SortDescription("GrowthRate",
                            ListSortDirection.Descending));
                    break;
            }

            dataView.Refresh();
        }

        private void ClearFilterButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Text = "";
            MinimumVisitorsTextBox.Text = "0";
            VisitorFilterComboBox.SelectedIndex = 0;
            SortComboBox.SelectedIndex = 0;

            dataView?.Refresh();
            UpdateRecordCount();
        }

        private void UpdateRecordCount()
        {
            int count = dataView?.Cast<object>().Count() ?? 0;
            RecordCountText.Text = $"目前顯示 {count} 筆資料";
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            TourismDataGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            TourismDataGrid.CommitEdit(DataGridEditingUnit.Row, true);

            var selected = tourismDataList
                .Where(x => x.IsSelected)
                .ToList();

            if (selected.Count == 0)
            {
                MessageBox.Show("請先勾選要匯出的景點資料。");
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "CSV 檔案 (*.csv)|*.csv",
                FileName = "臺南觀光資料.csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                StringBuilder csv = new StringBuilder();

                csv.AppendLine(
                    "觀光景點,購票人次,免費人次,假日人次,非假日人次,門票收入,去年同期人次,成長率");

                foreach (var x in selected)
                {
                    csv.AppendLine(string.Join(",",
                        CsvEscape(x.PlaceName),
                        CsvEscape(x.PaidVisitors),
                        CsvEscape(x.FreeVisitors),
                        CsvEscape(x.HolidayVisitors),
                        CsvEscape(x.WeekdayVisitors),
                        CsvEscape(x.TicketIncome),
                        CsvEscape(x.LastYearVisitors),
                        CsvEscape($"{x.GrowthRate:F2}%")));
                }

                File.WriteAllText(dialog.FileName,
                    csv.ToString(), new UTF8Encoding(true));

                MessageBox.Show($"成功匯出 {selected.Count} 筆資料！");
                StatusTextBlock.Text = "CSV 匯出完成。";
            }
            catch (Exception ex)
            {
                MessageBox.Show("匯出失敗：" + ex.Message);
            }
        }

        private string CsvEscape(string? value)
        {
            value ??= "";
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private void DrawTourismMap()
        {
            MapCanvas.Children.Clear();

            // 先繪製區域背景，再繪製標題，避免背景蓋住標題。
            AddMapRegion("北門、七股一帶", 25, 65, 300, 190);
            AddMapRegion("東山、楠西一帶", 540, 65, 400, 190);
            AddMapRegion("臺南市區、安平一帶", 300, 345, 420, 190);

            AddMapLabel("臺南北部沿海區", 30, 20, 22);
            AddMapLabel("臺南東部及山區", 540, 20, 22);
            AddMapLabel("臺南市區及安平", 300, 300, 22);

            var locations = new Dictionary<string, Point>
            {
                { "臺灣鹽業博物館", new Point(55, 90) },
                { "七股鹽山", new Point(55, 130) },
                { "北門遊客中心", new Point(55, 170) },
                { "井仔腳瓦盤鹽田", new Point(170, 90) },
                { "南鯤鯓代天府", new Point(170, 130) },

                { "尖山埤江南渡假村", new Point(570, 90) },
                { "烏山頭水庫風景區", new Point(570, 130) },
                { "曾文水庫", new Point(570, 170) },
                { "關仔嶺溫泉區", new Point(740, 90) },
                { "南元休閒農場", new Point(740, 130) },
                { "走馬瀨農場", new Point(740, 170) },
                { "烏樹林休閒園區", new Point(740, 210) },
                { "頑皮世界", new Point(570, 210) },

                { "麻豆代天府", new Point(350, 370) },
                { "延平郡王祠", new Point(350, 410) },
                { "赤崁樓", new Point(350, 450) },
                { "臺南孔子廟", new Point(350, 490) },
                { "祀典武廟", new Point(570, 370) },
                { "五妃廟", new Point(570, 410) },
                { "大天后宮", new Point(570, 450) },
                { "安平小鎮", new Point(570, 490) },
                { "虎頭埤風景區", new Point(740, 370) }
            };

            foreach (var item in tourismDataList)
            {
                if (!locations.TryGetValue(item.PlaceName, out Point point))
                    continue;

                Button marker = new Button
                {
                    Content = item.PlaceName,
                    Width = 145,
                    Height = 30,
                    FontSize = 11,
                    Padding = new Thickness(3),
                    Background = new SolidColorBrush(Color.FromRgb(220, 239, 250)),
                    ToolTip = $"遊客人次：{item.TotalVisitors:N0}\n門票收入：{TourismData.GetNumber(item.TicketIncome):N0} 元"
                };

                marker.Click += (s, e) =>
                {
                    MessageBox.Show(
                        $"景點：{item.PlaceName}\n" +
                        $"遊客人次：{item.TotalVisitors:N0}\n" +
                        $"假日人次：{TourismData.GetNumber(item.HolidayVisitors):N0}\n" +
                        $"非假日人次：{TourismData.GetNumber(item.WeekdayVisitors):N0}\n" +
                        $"門票收入：{TourismData.GetNumber(item.TicketIncome):N0} 元",
                        "景點資料");
                };

                Canvas.SetLeft(marker, point.X);
                Canvas.SetTop(marker, point.Y);
                MapCanvas.Children.Add(marker);
            }
        }

        private void AddMapLabel(string text, double x, double y, double size)
        {
            TextBlock label = new TextBlock
            {
                Text = text,
                FontSize = size,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(35, 75, 95))
            };

            Canvas.SetLeft(label, x);
            Canvas.SetTop(label, y);
            MapCanvas.Children.Add(label);
        }

        private void AddMapRegion(string text, double x, double y,
                                  double width, double height)
        {
            Rectangle rectangle = new Rectangle
            {
                Width = width,
                Height = height,
                Fill = new SolidColorBrush(Color.FromRgb(240, 247, 239)),
                Stroke = new SolidColorBrush(Color.FromRgb(150, 180, 150)),
                StrokeThickness = 1
            };

            Canvas.SetLeft(rectangle, x);
            Canvas.SetTop(rectangle, y);
            MapCanvas.Children.Add(rectangle);

            TextBlock label = new TextBlock
            {
                Text = text,
                FontSize = 13,
                Foreground = Brushes.DarkSlateGray
            };

            Canvas.SetLeft(label, x + 8);
            Canvas.SetTop(label, y + height - 23);
            MapCanvas.Children.Add(label);
        }

        private void ExportPdfButton_Click(object sender, RoutedEventArgs e)
        {
            if (tourismDataList.Count == 0)
            {
                MessageBox.Show("請先載入觀光資料。");
                return;
            }

            double visitors = tourismDataList.Sum(x => x.TotalVisitors);
            double income = tourismDataList.Sum(
                x => TourismData.GetNumber(x.TicketIncome));

            double lastYear = tourismDataList.Sum(
                x => TourismData.GetNumber(x.LastYearVisitors));

            string growth = lastYear > 0
                ? $"{(visitors - lastYear) / lastYear * 100:F2}%"
                : "無法計算";

            var topFive = tourismDataList
                .OrderByDescending(x => x.TotalVisitors)
                .Take(5)
                .ToList();

            FlowDocument document = new FlowDocument
            {
                PagePadding = new Thickness(50),
                PageWidth = 793,
                PageHeight = 1122,
                FontFamily = new FontFamily("Microsoft JhengHei"),
                FontSize = 12
            };

            document.Blocks.Add(new Paragraph(
                new Run("臺南觀光數據分析報告"))
            {
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center
            });

            document.Blocks.Add(new Paragraph(
                new Run("報告日期：" + DateTime.Now.ToString("yyyy/MM/dd HH:mm"))));

            document.Blocks.Add(new Paragraph(
                new Run("景點總數：" + tourismDataList.Count + " 個")));

            document.Blocks.Add(new Paragraph(
                new Run("總遊客人次：" + visitors.ToString("N0") + " 人次")));

            document.Blocks.Add(new Paragraph(
                new Run("總門票收入：" + income.ToString("N0") + " 元")));

            document.Blocks.Add(new Paragraph(
                new Run("整體去年同期成長率：" + growth)));

            document.Blocks.Add(new Paragraph(
                new Run("遊客人次前五名景點"))
            {
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 20, 0, 8)
            });

            foreach (var item in topFive)
            {
                document.Blocks.Add(new Paragraph(
                    new Run($"{item.PlaceName}：{item.TotalVisitors:N0} 人次，成長率 {item.GrowthRate:F2}%")));
            }

            document.Blocks.Add(new Paragraph(
                new Run("假日與非假日遊客人次比較"))
            {
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 20, 0, 8)
            });

            foreach (var item in tourismDataList)
            {
                document.Blocks.Add(new Paragraph(
                    new Run($"{item.PlaceName}：假日 {TourismData.GetNumber(item.HolidayVisitors):N0} 人次，非假日 {TourismData.GetNumber(item.WeekdayVisitors):N0} 人次")));
            }

            document.Blocks.Add(new Paragraph(
                new Run("資料來源：" + SourceText.Text)));

            PrintDialog printDialog = new PrintDialog();

            if (printDialog.ShowDialog() == true)
            {
                IDocumentPaginatorSource paginator = document;

                printDialog.PrintDocument(
                    paginator.DocumentPaginator,
                    "臺南觀光數據分析報告");

                MessageBox.Show(
                    "已送出列印工作。若要產生 PDF，請在印表機中選擇 Microsoft Print to PDF。");
            }
        }
    }
}