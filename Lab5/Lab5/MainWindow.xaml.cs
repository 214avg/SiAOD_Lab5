using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Diagnostics;

namespace Lab5
{
    public partial class MainWindow : Window
    {
        private Graph graph = new Graph();
        private readonly Random rnd = new Random(0);

        public MainWindow()
        {
            InitializeComponent();


            this.Loaded += (_, __) => { PositionNodesCircle(); Redraw(); };
        }


        private void BtnLoad_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "TXT,CSV|*.txt;*.csv|All|*.*" };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    graph = Graph.LoadGraphFromFile(dlg.FileName);
                    PositionNodesCircle();
                    Redraw();
                    MessageBox.Show("Граф загружен: V=" + graph.NodeCount + "  E=" + graph.EdgeCount, "");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при загрузке: " + ex.Message, "Ошибка");
                }
            }
        }

        private void BtnAddNode_Click(object sender, RoutedEventArgs e)
        {
            int id = graph.AddNode();
            PositionNodesCircle();
            Redraw();
        }

        private void BtnAddEdge_Click(object sender, RoutedEventArgs e)
        {
            // простое модальное окно для ввода u, v, w
            var wnd = new Window { Title = "Добавить ребро", Width = 300, Height = 300, WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this };
            var panel = new StackPanel { Margin = new Thickness(8) };
            panel.Children.Add(new TextBlock { Text = $"Индексы вершин (0..{Math.Max(0, graph.NodeCount - 1)})" });
            var l1 = new Label() { Content = "Индекс 1" };
            var tbU = new TextBox { Margin = new Thickness(0, 4, 0, 4)};
            var l2 = new Label() { Content = "Индекс 2" };
            var tbV = new TextBox { Margin = new Thickness(0, 4, 0, 4)};

            var l3 = new Label() { Content = "Вес ребра" };
            var tbW = new TextBox { Margin = new Thickness(0, 4, 0, 4)};
            var btnOk = new Button { Content = "OK", Width = 80, Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            panel.Children.Add(l1);
            panel.Children.Add(tbU);

            panel.Children.Add(l2);
            panel.Children.Add(tbV);

            panel.Children.Add(l3);
            panel.Children.Add(tbW);

            panel.Children.Add(btnOk);

            wnd.Content = panel;

            btnOk.Click += (_, __) =>
            {
                if (!int.TryParse(tbU.Text, out int u) || !int.TryParse(tbV.Text, out int v) || !double.TryParse(tbW.Text, out double w))
                {
                    MessageBox.Show("Некорректный ввод. Введите целые индексы вершин и числовой вес.");
                    return;
                }
                try
                {
                    graph.AddEdge(u, v, w);
                    wnd.Close();
                    PositionNodesCircle();
                    Redraw();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка: " + ex.Message);
                }
            };

            wnd.ShowDialog();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            graph = new Graph();
            Redraw();
        }

        private void BtnKruskal_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var (mst, total) = Kruskal.BuildMST(graph);
                TxtMstInfo.Text = $"MST вес = {total}; рёбер в остове = {mst.Count}";
                Redraw(mstEdges: mst);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при выполнении Kruskal: " + ex.Message);
            }
        }

        private void BtnShortest_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TbSource.Text, out int s) || !int.TryParse(TbTarget.Text, out int t))
            {
                MessageBox.Show("Введите индексы вершин (целые числа). Индексация с 0 до n-1.");
                return;
            }
            if (s < 0 || s >= graph.NodeCount || t < 0 || t >= graph.NodeCount)
            {
                MessageBox.Show("Индексы вне диапазона.");
                return;
            }

            var (dist, prev) = Dijkstra.Run(graph, s);
            if (double.IsPositiveInfinity(dist[t]))
            {
                TxtShortest.Text = "Путь: нет пути";
                Redraw();
                return;
            }
            var path = new List<int>();
            for (int cur = t; cur != -1; cur = prev[cur]) path.Add(cur);
            path.Reverse();
            TxtShortest.Text = $"Расстояние = {dist[t]}; путь: {string.Join(" -> ", path)}";

            // подсветка пути
            var pathEdges = new HashSet<(int, int)>();
            for (int i = 0; i + 1 < path.Count; i++) pathEdges.Add((path[i], path[i + 1]));
            Redraw(pathEdges: pathEdges);
        }

        private void BtnBenchmark_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Список для хранения результатов замеров
                var results = new List<BenchmarkRow>();

                // Размеры графов
                var sizes = new int[] { 50, 100, 200 };

                // Плотность графа (отношение числа рёбер к максимально возможному)
                var densities = new double[] { 0.05, 0.1, 0.5 };

                // Перебираем все комбинации числа вершин и плотности
                foreach (var n in sizes)
                {
                    foreach (var d in densities)
                    {
                        // Генерируем случайный граф с n вершинами и плотностью d
                        var g = Graph.RandomGraph(n, d, rnd);

                        // Засекаем время работы алгоритма Крускала
                        var sw = Stopwatch.StartNew();
                        var (mst, total) = Kruskal.BuildMST(g); // строим МОД
                        sw.Stop();

                        // Сохраняем результат в список
                        results.Add(new BenchmarkRow
                        {
                            N = n,                   // число вершин
                            M = g.EdgeCount,         // число рёбер
                            Density = d,             // плотность графа
                            KruskalMs = sw.Elapsed.TotalMilliseconds // время работы в мс
                        });
                    }
                }

                // Показываем результаты в DataGrid
                ResultsGrid.ItemsSource = results;
            }
            catch (Exception ex)
            {
                // Если что-то пошло не так — показываем сообщение
                MessageBox.Show("Ошибка при анализе: " + ex.Message);
            }
        }


        // Метод размещает все вершины графа по кругу на Canvas
        private void PositionNodesCircle()
        {
            int n = graph.NodeCount;   // число вершин
            if (n == 0) return;        // если нет вершин — ничего не делаем

            // Получаем размеры Canvas
            double w = GraphCanvas.ActualWidth;
            double h = GraphCanvas.ActualHeight;

            // Если размеры ещё не вычислены (NaN или 0), берём Width/Height или дефолтные значения
            if (double.IsNaN(w) || w == 0) w = GraphCanvas.Width > 0 ? GraphCanvas.Width : 800;
            if (double.IsNaN(h) || h == 0) h = GraphCanvas.Height > 0 ? GraphCanvas.Height : 600;

            // Центр круга
            double cx = w / 2;
            double cy = h / 2;

            // Радиус круга для размещения вершин
            double R = Math.Min(w, h) / 2 - 60;
            if (R < 80) R = 200;  // минимальный радиус для маленьких Canvas
            
            // Расставляем вершины по окружности равномерно
            for (int i = 0; i < n; i++)
            {
                double ang = 2 * Math.PI * i / n;  // угол для i-й вершины
                graph.SetPosition(i, cx + R * Math.Cos(ang), cy + R * Math.Sin(ang));
                // x = центр + R*cos(угол), y = центр + R*sin(угол)
            }
        }

        // можно передать список МОД рёбер для подсветки, либо путь
        private void Redraw(List<(int u, int v, double w)> mstEdges = null, HashSet<(int, int)> pathEdges = null)
        {
            // Очищаем Canvas перед новой отрисовкой
            GraphCanvas.Children.Clear();

            // Рисуем рёбра
            foreach (var e in graph.GetEdgesForDrawing())
            {
                // Создаём линию от вершины u к вершине v
                var line = new Line { X1 = e.X1, Y1 = e.Y1, X2 = e.X2, Y2 = e.Y2, StrokeThickness = 1.5 };

                // Проверяем, принадлежит ли ребро МОД
                bool isMst = mstEdges != null && mstEdges.Any(x => (x.u == e.U && x.v == e.V) || (x.u == e.V && x.v == e.U));

                // Проверяем, принадлежит ли ребро кратчайшему пути
                bool isPath = pathEdges != null && (pathEdges.Contains((e.U, e.V)) || pathEdges.Contains((e.V, e.U)));

                // Выбираем цвет линии
                if (isMst) line.Stroke = Brushes.OrangeRed;  // МОД
                else if (isPath) line.Stroke = Brushes.Green; // кратчайший путь
                else line.Stroke = Brushes.Gray;              // обычное ребро

                // Добавляем линию на Canvas
                GraphCanvas.Children.Add(line);

                // Подпись веса ребра (в центре линии)
                var midX = (e.X1 + e.X2) / 2;
                var midY = (e.Y1 + e.Y2) / 2;
                var tb = new TextBlock { Text = e.Weight.ToString("0.##"), FontSize = 12, Background = Brushes.White };
                Canvas.SetLeft(tb, midX + 4);
                Canvas.SetTop(tb, midY + 4);
                GraphCanvas.Children.Add(tb);
            }

            // вершины
            for (int i = 0; i < graph.NodeCount; i++)
            {
                // Получаем координаты вершины
                var (x, y) = graph.GetPosition(i);

                // Создаём окружность для вершины
                var el = new Ellipse { Width = 30, Height = 30, Stroke = Brushes.Black, Fill = Brushes.LightBlue, StrokeThickness = 1.2 };
                Canvas.SetLeft(el, x - 15); // центрируем по X
                Canvas.SetTop(el, y - 15);  // центрируем по Y
                GraphCanvas.Children.Add(el);

                // Подписываем вершину номером
                var tb = new TextBlock { Text = i.ToString(), FontWeight = FontWeights.Bold };
                Canvas.SetLeft(tb, x - 6);
                Canvas.SetTop(tb, y - 10);
                GraphCanvas.Children.Add(tb);
            }
        }

        // Строка сравнения
        public class BenchmarkRow
        {
            public int N { get; set; }
            public int M { get; set; }
            public double Density { get; set; }
            public double KruskalMs { get; set; }
        }
    }

    // Граф
    public class Graph
    {
        // Список словарей смежности: для каждой вершины хранятся соседние вершины и вес ребра
        private List<Dictionary<int, double>> adj = new List<Dictionary<int, double>>();

        // Список координат вершин для визуализации: (x, y) каждой вершины
        private List<(double x, double y)> pos = new List<(double x, double y)>();

        // Свойство, которое возвращает число вершин в графе
        public int NodeCount => adj.Count;

        // Свойство, которое возвращает число рёбер в графе
        public int EdgeCount
        {
            get
            {
                int cnt = 0;

                // Проходим по всем вершинам и суммируем количество соседей
                for (int i = 0; i < adj.Count; i++) cnt += adj[i].Count;

                // Делим на 2, потому что граф неориентированный, и каждое ребро хранится дважды
                return cnt / 2;
            }
        }

        // Метод добавляет новую вершину в граф
        public int AddNode()
        {
            // Создаём пустой словарь смежности для новой вершины
            adj.Add(new Dictionary<int, double>());

            // Задаём начальные координаты (0,0) для визуализации
            pos.Add((0, 0));

            // Возвращаем индекс новой вершины
            return adj.Count - 1;
        }

        // Метод задаёт координаты вершины v для визуализации
        public void SetPosition(int v, double x, double y)
        {
            pos[v] = (x, y);
        }

        // Метод возвращает координаты вершины v
        public (double, double) GetPosition(int v) => pos[v];


        // Метод добавляет ребро между вершинами u и v с весом w
        public void AddEdge(int u, int v, double w)
        {
            if (u < 0 || v < 0 || u >= NodeCount || v >= NodeCount) throw new ArgumentOutOfRangeException("Индексы вершин вне диапазона.");
            if (u == v) throw new ArgumentException("Петли запрещены.");
            adj[u][v] = w;
            adj[v][u] = w;
        }

        // Метод возвращает рёбра вместе с координатами вершин для визуализации на Canvas
        public IEnumerable<(int U, int V, double Weight, double X1, double Y1, double X2, double Y2)> GetEdgesForDrawing()
        {
            // Множество, чтобы не добавлять одно и то же ребро дважды (для неориентированного графа)
            var seen = new HashSet<(int, int)>();

            // Проходим по всем вершинам графа
            for (int u = 0; u < adj.Count; u++)
            {
                // Проходим по всем соседям вершины u
                foreach (var kv in adj[u])
                {
                    int v = kv.Key;        // номер соседней вершины
                    double w = kv.Value;   // вес ребра

                    // Если ребро (v,u) уже добавлено — пропускаем, чтобы не дублировать
                    if (seen.Contains((v, u))) continue;

                    // Отмечаем ребро (u,v) как добавленное
                    seen.Add((u, v));

                    // Получаем координаты вершин для отрисовки
                    var (x1, y1) = pos[u]; // координаты вершины u
                    var (x2, y2) = pos[v]; // координаты вершины v

                    // Возвращаем кортеж с информацией о ребре и координатах для рисования
                    yield return (u, v, w, x1, y1, x2, y2);
                }
            }
        }


        // Метод возвращает список всех рёбер графа
        public List<(int u, int v, double w)> EdgeList()
        {
            // Создаём пустой список, куда будем добавлять рёбра
            var res = new List<(int, int, double)>();

            // Множество, чтобы не добавлять одно и то же ребро дважды (для неориентированного графа)
            var seen = new HashSet<(int, int)>();

            // Проходим по всем вершинам графа
            for (int u = 0; u < adj.Count; u++)
            {
                // Проходим по всем соседям вершины u
                foreach (var kv in adj[u])
                {
                    int v = kv.Key;        // номер соседней вершины
                    double w = kv.Value;   // вес ребра

                    // Если ребро (v,u) уже добавлено — пропускаем (чтобы не дублировать)
                    if (seen.Contains((v, u))) continue;

                    // Отмечаем ребро (u,v) как добавленное
                    seen.Add((u, v));

                    // Добавляем ребро в список
                    res.Add((u, v, w));
                }
            }

            // Возвращаем список всех рёбер
            return res;
        }

        // метод, который возвращает соседей вершины
        public IEnumerable<KeyValuePair<int, double>> Neighbors(int v) => adj[v];


        // Случайный граф
        public static Graph RandomGraph(int n, double density, Random rnd)
        {
            var g = new Graph();
            for (int i = 0; i < n; i++) g.AddNode();

            // создаём базовую цепочку для связности
            for (int i = 0; i < n - 1; i++)
            {
                double w = Math.Round(1 + rnd.NextDouble() * 99, 2);
                g.AddEdge(i, i + 1, w);
            }

            // добавляем случайные ребра для плотности
            int maxEdges = n * (n - 1) / 2;
            int targetEdges = (int)(density * maxEdges);
            int additionalEdges = targetEdges - (n - 1);

            var allPairs = new List<(int, int)>();
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (!g.Neighbors(i).Any(kv => kv.Key == j)) allPairs.Add((i, j));

            for (int k = 0; k < additionalEdges && allPairs.Count > 0; k++)
            {
                int idx = rnd.Next(allPairs.Count);
                var (u, v) = allPairs[idx];
                double w = Math.Round(1 + rnd.NextDouble() * 99, 2);
                g.AddEdge(u, v, w);
                allPairs.RemoveAt(idx);
            }

            return g;
        }

        // Загрузка из файла
        // Поддерживает только матрицу смежности (n × n) или матрицу инцидентности (n × m)
        // Файл должен содержать только числа, строки разделены переносом строки
        public static Graph LoadGraphFromFile(string path)
        {
            // Читаем все строки из файла и убираем пустые
            var rawLines = File.ReadAllLines(path)
                               .Select(l => l.Trim())
                               .Where(l => !string.IsNullOrEmpty(l))
                               .ToList();

            // Проверка файл не пустой
            if (rawLines.Count == 0) throw new InvalidDataException("Файл пустой.");

            // Разбиваем первую строку на числа, чтобы определить формат
            var firstTokens = rawLines[0].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                                         .Select(int.Parse)
                                         .ToArray();

            int n;       // число вершин
            int m = -1;  // число рёбер для матрицы инцидентности
            bool isIncidence = false; // флаг, что граф задан матрицей инцидентности

            // Если в первой строке два числа — это матрица инцидентности n m
            if (firstTokens.Length == 2)
            {
                n = firstTokens[0];
                m = firstTokens[1];
                isIncidence = true;
            }
            // Если одно число, это матрица смежности n
            else if (firstTokens.Length == 1)
            {
                n = firstTokens[0];
            }
            else
            {
                throw new InvalidDataException("Неверный формат первой строки файла.");
            }

            // Если матрица инцидентности
            if (isIncidence)
            {
                // Берём следующие n строк для матрицы и создаём List<List<string>> для BuildFromIncidence
                var matLines = rawLines.Skip(1).Take(n)
                                       .Select(l => l.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                                       .ToList())
                                       .ToList();

                // Строим граф из матрицы инцидентности
                return BuildFromIncidence(n, m, matLines, null);
            }
            else
            {
                // Для матрицы смежности берём следующие n строк и создаём double[][]
                var mat = rawLines.Skip(1).Take(n)
                                  .Select(l => l.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                                  .Select(double.Parse)
                                  .ToArray())
                                  .ToArray();

                // Строим граф из матрицы смежности
                return BuildFromAdjacency(n, mat);
            }
        }



        // Метод для построения графа из матрицы смежности
        private static Graph BuildFromAdjacency(int n, double[][] mat)
        {
            // Создаём новый пустой граф
            var g = new Graph();

            // Добавляем n вершин в граф
            for (int i = 0; i < n; i++) g.AddNode();

            // Проходим по верхнему треугольнику матрицы (неориентированный граф)
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    // Берём вес ребра между вершинами i и j
                    double w = mat[i][j];

                    // Если вес не 0, добавляем ребро в граф
                    if (w != 0) g.AddEdge(i, j, w);
                }

            // Возвращаем построенный граф
            return g;
        }


        // Список токенов (строк) длины n, каждый содержит m токенов (цифр)
        // weights null или массив длины m
        private static Graph BuildFromIncidence(int n, int m, List<List<string>> matLines, double[] weights)
        {
            var g = new Graph();
            for (int i = 0; i < n; i++) g.AddNode();

            // составим по колонкам список непустых позиций
            for (int col = 0; col < m; col++)
            {
                var endpoints = new List<(int row, double val)>();
                for (int row = 0; row < n; row++)
                {
                    string token = matLines[row][col];
                    if (double.TryParse(token, out double v) && Math.Abs(v) > 0.0)
                    {
                        endpoints.Add((row, v));
                    }
                    else
                    {
                        // если записано не число или 0 -> пропускаем
                        if (token.Trim() != "0" && token.Trim() != "")
                        {
                            // попробовать всё же считать как 1
                            if (token == "1") endpoints.Add((row, 1.0));
                        }
                    }
                }

                if (endpoints.Count == 0)
                {
                    // столбец без вершин — игнорируем
                    continue;
                }
                else if (endpoints.Count == 2)
                {
                    int u = endpoints[0].row;
                    int v = endpoints[1].row;
                    double w = 1.0;
                    if (weights != null) w = weights[col];
                    else
                    {
                        // если в матрице инцидентности запись не бинарная (например вес указан внутри), попробуем взять ненулевое значение
                        double firstVal = Math.Abs(endpoints[0].val) > 0 ? Math.Abs(endpoints[0].val) : Math.Abs(endpoints[1].val);
                        if (firstVal != 1.0) w = firstVal;
                    }
                    // для неориентированного графа запись обычно 1 и 1
                    g.AddEdge(u, v, w);
                }
                else if (endpoints.Count > 2)
                {
                    // неподдерживаемая ситуация для простого неориентированного графа
                    throw new InvalidDataException($"Колонка {col} матрицы инцидентности имеет более двух непустых значений (вершин): {endpoints.Count}.");
                }
                else if (endpoints.Count == 1)
                {
                    // колонка с одним непустым — возможно петля или вес указан странно — пропустим или бросим ошибку
                    // будем игнорировать такие столбцы (петли не нужны для простого остова)
                    continue;
                }
            }

            return g;
        }

        private static List<string> TokenizeLine(string line)
        {
            // разделители: пробелы, табы, запятые, точки с запятой
            return line.Split(new[] { ' ', '\t', ',', ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }
    }


    // Краскал
    public static class Kruskal
    {
        // Метод для построения минимального остовного дерева (МОД)
        public static (List<(int u, int v, double w)> mod, double totalWeight) BuildMST(Graph g)
        {
            // Сохраняем число вершин графа
            int n = g.NodeCount;

            // Получаем список всех рёбер графа
            var edges = g.EdgeList();

            // Сортируем рёбра по возрастанию веса
            edges.Sort((a, b) => a.w.CompareTo(b.w));

            // Создаём структуру Union-Find для отслеживания соединённых компонент
            var uf = new UnionFind(n);

            // Список рёбер, которые войдут в МОД
            var res = new List<(int, int, double)>();

            // Общий вес МОД
            double total = 0;

            // Проходим по всем рёбрам в порядке возрастания веса
            foreach (var e in edges)
            {
                // Если вершины ребра принадлежат разным компонентам
                if (uf.Find(e.u) != uf.Find(e.v))
                {
                    // Объединяем их в одну компоненту
                    uf.Union(e.u, e.v);

                    // Добавляем ребро в МОД
                    res.Add(e);

                    // Увеличиваем общий вес МОД
                    total += e.w;
                }
            }

            // Проверяем, что граф связный (все вершины объединены)
            int comp = uf.CountComponents();
            if (comp > 1) throw new InvalidOperationException(
                "Граф несвязный; МОД для всех вершин не существует."
            );

            // Возвращаем МОД и его общий вес
            return (res, total);
        }
    }



    // Непересек множеств
    public class UnionFind
    {
        private int[] p;
        private int[] r;
        private int components;

        public UnionFind(int n)
        {
            p = new int[n]; r = new int[n];
            for (int i = 0; i < n; i++) { p[i] = i; r[i] = 0; }
            components = n;
        }

        public int Find(int x) { if (p[x] == x) return x; p[x] = Find(p[x]); return p[x]; }
        public void Union(int a, int b) { a = Find(a); b = Find(b); if (a == b) return; if (r[a] < r[b]) p[a] = b; else if (r[b] < r[a]) p[b] = a; else { p[b] = a; r[a]++; } components--; }
        public int CountComponents() => components;
    }

    // Дейкстра
    public static class Dijkstra
    {
        public static (double[] dist, int[] prev) Run(Graph g, int src)
        {
            int n = g.NodeCount;
            // массив расстояний от исходной вершины до всех остальных
            var dist = Enumerable.Repeat(double.PositiveInfinity, n).ToArray();
            // массив для восстановления пути
            // prev[v] — предыдущая вершина на пути к v
            var prev = Enumerable.Repeat(-1, n).ToArray();
            dist[src] = 0;
            // создаём очередь с приоритетом
            var pq = new SimplePriorityQueue();
            pq.Push(src, 0); // кладём исходную вершину в очередь
            while (pq.Count > 0)
            { 
                // берём вершину с минимальным расстоянием из очереди
                var (v, d) = pq.Pop();
                if (d > dist[v]) continue;
                foreach (var kv in g.Neighbors(v))
                {

                    int to = kv.Key; double w = kv.Value;
                    if (dist[to] > dist[v] + w)
                    {
                        // обновляем минимальное расстояние до соседа
                        dist[to] = dist[v] + w;
                        // запоминаем, что откуда пришли к этой вершине
                        prev[to] = v;
                        // добавляем соседа в очередь, чтобы дальше обойти его соседей
                        pq.Push(to, dist[to]);
                    }
                }
            }
            return (dist, prev);
        }
    }

    // Очередь с приоритетом
    public class SimplePriorityQueue
    {
        private SortedSet<PQNode> set = new SortedSet<PQNode>();
        private int seq = 0;

        public void Push(int id, double val) { set.Add(new PQNode(id, val, seq++)); }
        public (int id, double val) Pop() { var it = set.Min; set.Remove(it); return (it.Id, it.Val); }
        public int Count => set.Count;
    }

    // Узел сравниваемый
    public class PQNode : IComparable<PQNode>
    {
        public int Id;
        public double Val;
        public int Seq;

        public PQNode(int id, double val, int seq) { Id = id; Val = val; Seq = seq; }
        public int CompareTo(PQNode other)
        {
            int c = Val.CompareTo(other.Val);
            if (c != 0) return c;
            c = Id.CompareTo(other.Id);
            if (c != 0) return c;
            return Seq.CompareTo(other.Seq);
        }
    }
}
