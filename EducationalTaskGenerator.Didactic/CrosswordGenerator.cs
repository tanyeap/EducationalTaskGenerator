using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System.Text;

namespace EducationalTaskGenerator.Didactic
{
    public sealed class CrosswordGenerator : ITaskGenerator
    {
        private const int MinWords = 3;
        private const int MaxWords = 8;  //>слов нельзя

        private const int AnchorPool = 3; //из 3 самых длинных слов выбираем 1
        private readonly Random _random;

        public CrosswordGenerator(Random? random = null)
        {
            _random = random ?? new Random();
        }

        public GeneratedTask Generate(Topic topic)
        {
            if (topic?.Terms is null)
                throw new ArgumentException("Тема не содержит понятий.", nameof(topic));

            //берем понятия: не пустое и длина >=2 
            var terms = topic.Terms
                .Where(t => !string.IsNullOrWhiteSpace(t.Word))
                .Select(t => new Term { Word = t.Word.Trim(), Definition = t.Definition })
                .Where(t => t.Word.Length >= 2 && !t.Word.Contains(' '))
                .OrderBy(t => _random.Next())
                .Take(MaxWords)
                .ToList();

            if (terms.Count < MinWords)
                throw new InvalidOperationException(
                    $"Для кроссворда необходимо минимум {MinWords} понятий. " +
                    $"В теме «{topic.Name}» найдено {terms.Count}.");

            var placed = BuildGrid(terms); //строим сетку

            if (placed.Count < 2)
                throw new InvalidOperationException(
                    "Не удалось составить кроссворд: пересечения между словами не найдены.");

            var task = new GeneratedTask
            {
                Title = $"Кроссворд: {topic.Name}",
                Instructions = "Прочитайте определения. Подберите к каждому подходящее слово и решите кроссворд.",
                Content = RenderQuestion(placed), //сетка + вопросы
                Answers = RenderAnswers(placed) //ответы
            };
            //структур данные
            if (placed.Count > 0)
            {
                //находим границы сетки
                int minR = placed[0].Row;
                int minC = placed[0].Col;
                int maxR = 0;
                int maxC = 0;

                foreach (var p in placed)
                {
                    //мин
                    if (p.Row < minR) minR = p.Row;
                    if (p.Col < minC) minC = p.Col;
                    //макс
                    int lastRow, lastCol;
                    if (p.Horizontal)
                    {
                        lastRow = p.Row;
                        lastCol = p.Col + p.GridWord.Length - 1;
                    }
                    else
                    {
                        lastRow = p.Row + p.GridWord.Length - 1;
                        lastCol = p.Col;
                    }
                    if (lastRow > maxR) maxR = lastRow;
                    if (lastCol > maxC) maxC = lastCol;
                }
                int rows = maxR - minR + 1;
                int cols = maxC - minC + 1;

                //заполняем данные для экспорта
                task.CrosswordGrid = BuildGridArray(placed, minR, minC, rows, cols);
                task.HorizontalClues = BuildCluesList(placed, horizontal: true);
                task.VerticalClues = BuildCluesList(placed, horizontal: false);
            }
            return task;
        }

        //одно слово в сетке
        private sealed class PlacedWord
        {
            public string Word = "";    //исходный регистр(для ответов)
            public string GridWord = "";    //верхний регистр(для сетки)
            public string Definition = "";      
            public int Row;   
            public int Col;     
            public bool Horizontal;     //true - по горизонтали, false - по вертикали
            public int Number;     
        }

        //создаем матрицу для PDF
        private static string?[,] BuildGridArray(List<PlacedWord> placed, int minR, int minC, int rows, int cols)
        {
            var grid = new string?[rows, cols];

            //размечаем все клетки слов как пустые
            foreach (var p in placed)
            {
                for (int i = 0; i < p.GridWord.Length; i++)
                {
                    int r = p.Horizontal ? p.Row : p.Row + i;
                    int c = p.Horizontal ? p.Col + i : p.Col;
                    grid[r - minR, c - minC] = "";
                }
            }
            //затем проставляем номера в стартовые клетки
            foreach (var p in placed)
            {
                grid[p.Row - minR, p.Col - minC] = p.Number.ToString();
            }

            return grid;
        }

        //собираем список вопросов 
        private static List<string> BuildCluesList(List<PlacedWord> placed, bool horizontal)
        {
            var list = placed.Where(p => p.Horizontal == horizontal).OrderBy(p => p.Number).ToList();
            var clues = new List<string>();
            foreach (var p in list)
            {
                clues.Add($"{p.Number}. {p.Definition}");
            }
            return clues;
        }

        //построение сетки
        private List<PlacedWord> BuildGrid(List<Term> terms)
        {
            var byLength = terms.OrderByDescending(t => t.Word.Length).ToList();
            var poolSize = Math.Min(AnchorPool, byLength.Count);
            var anchor = byLength[_random.Next(poolSize)];

            var placed = new List<PlacedWord>(); //уже поставленные слова
            var cells = new Dictionary<(int, int), char>(); //занятые клетки(координаты - буква)

            //ставим первое слово горизонт в (0,0)
            var first = new PlacedWord
            {
                Word = anchor.Word,
                GridWord = anchor.Word.ToUpperInvariant(),
                Definition = anchor.Definition,
                Row = 0,
                Col = 0,
                Horizontal = true
            };
            Place(first, cells);
            placed.Add(first);

            //остальные по убыванию длины 
            var rest = terms
                .Where(t => !ReferenceEquals(t, anchor))
                .OrderByDescending(t => t.Word.Length + _random.Next(-2, 3)) //добавила случ разброс к длине слова при сортировке
                .ToList();

            foreach (var t in rest)
            {
                var candidate = TryFindPlacement(t.Word.ToUpperInvariant(), placed, cells); //пытаемся встроить слово, ищем пересечение
                if (candidate is null) continue; //не удалось - пропускаем

                //заполняем исходные данные
                candidate.Word = t.Word;
                candidate.Definition = t.Definition;
                Place(candidate, cells);
                placed.Add(candidate);
            }
            NumberWords(placed);
            return placed;
        }

        //записываем буквы слова в cells по координатам
        private static void Place(PlacedWord w, Dictionary<(int, int), char> cells)
        {
            if (w.Horizontal)
            {
                for (int i = 0; i < w.GridWord.Length; i++) //по горизонтали
                    cells[(w.Row, w.Col + i)] = w.GridWord[i];
            }
            else
            {
                for (int i = 0; i < w.GridWord.Length; i++) //по вертикали
                    cells[(w.Row + i, w.Col)] = w.GridWord[i];
            }
        }

        //куда поставить слово
        private static PlacedWord? TryFindPlacement(
            string upperWord,
            List<PlacedWord> placed,
            Dictionary<(int, int), char> cells)
        {
            var candidates = new List<PlacedWord>();
            foreach (var anchor in placed) //перебираем все уже стоящие слова
            {
                for (int i = 0; i < anchor.GridWord.Length; i++)
                {
                    int anchorRow, anchorCol;
                    if (anchor.Horizontal)
                    {
                        anchorRow = anchor.Row;
                        anchorCol = anchor.Col + i;
                    }
                    else
                    {
                        anchorRow = anchor.Row + i;
                        anchorCol = anchor.Col;
                    }
                    
                    //и все буквы нового слова, ищем совпадение
                    for (int j = 0; j < upperWord.Length; j++)
                    {
                        if (upperWord[j] != anchor.GridWord[i]) continue;
                        PlacedWord candidate; //новое слово ставим перпенд
                        if (anchor.Horizontal)
                        {
                            candidate = new PlacedWord //буква anchor и j нового слова в одной клетке
                            {
                                GridWord = upperWord,
                                Horizontal = false,
                                Row = anchorRow - j,
                                Col = anchorCol
                            };
                        }
                        else
                        {
                            candidate = new PlacedWord
                            {
                                GridWord = upperWord,
                                Horizontal = true,
                                Row = anchorRow,
                                Col = anchorCol - j
                            };
                        }
                        //проверяем, что слова не слипнутся
                        if (CanPlace(candidate, cells) && !HasSameDirectionOverlap(candidate, placed))
                        {
                            candidates.Add(candidate);
                        }
                    }
                }
            }
            if (candidates.Count == 0)
                return null;

            //cчитаем каких слов сейчас меньше(гориз или вертик)
            int horizCount = 0;
            int vertCount = 0;
            foreach (var p in placed)
            {
                if (p.Horizontal) horizCount++;
                else vertCount++;
            }
            bool preferHorizontal = horizCount <= vertCount;
            foreach (var c in candidates) //cначала ищем вариант нужного направления для баланса
            {
                if (c.Horizontal == preferHorizontal)
                    return c;
            }
            return candidates[0]; //если нет берем любой допустимый
        }
        
        //можно ли слово поставить в cells
        private static bool CanPlace(PlacedWord w, Dictionary<(int, int), char> cells)
        {
            for (int i = 0; i < w.GridWord.Length; i++)
            {
                int r, c;
                if (w.Horizontal)
                {
                    r = w.Row;
                    c = w.Col + i;
                }
                else
                {
                    r = w.Row + i;
                    c = w.Col;
                }

                if (cells.TryGetValue((r, c), out var existing))
                {
                    if (existing != w.GridWord[i]) return false; //клетка занята - это пересечение, буквы должны совпасть
                    continue;
                }
                //клетка пуста - перпенд соседи должны быть свободны
                int r1, c1, r2, c2;
                if (w.Horizontal)
                {
                    r1 = r - 1; c1 = c; //сверху
                    r2 = r + 1; c2 = c; //снизу
                }
                else
                {
                    r1 = r; c1 = c - 1; //слева
                    r2 = r; c2 = c + 1; //справа
                }
                if (cells.ContainsKey((r1, c1)) || cells.ContainsKey((r2, c2)))
                    return false;
            }

            //слово не должно упираться в другие слова
            int beforeRow, beforeCol, afterRow, afterCol;
            if (w.Horizontal)
            {
                beforeRow = w.Row; beforeCol = w.Col - 1;      
                afterRow = w.Row; afterCol = w.Col + w.GridWord.Length;
            }
            else
            {
                beforeRow = w.Row - 1; beforeCol = w.Col;
                afterRow = w.Row + w.GridWord.Length; afterCol = w.Col;
            } 

            if (cells.ContainsKey((beforeRow, beforeCol))) return false;
            if (cells.ContainsKey((afterRow, afterCol))) return false;
            return true;
        }

        //проверка, что слово не перекрывает другое слово той же ориентации
        private static bool HasSameDirectionOverlap(PlacedWord candidate, List<PlacedWord> placed)
        {
            foreach (var p in placed)
            {
                if (p.Horizontal != candidate.Horizontal) continue;
                if (candidate.Horizontal)
                {
                    //разные строки - пересекаться не могут
                    if (p.Row != candidate.Row) continue;
                    var lo = Math.Max(p.Col, candidate.Col);
                    var hi = Math.Min(p.Col + p.GridWord.Length, candidate.Col + candidate.GridWord.Length);
                    if (lo < hi) return true;
                }
                else
                {
                    if (p.Col != candidate.Col) continue;

                    var lo = Math.Max(p.Row, candidate.Row);
                    var hi = Math.Min(p.Row + p.GridWord.Length, candidate.Row + candidate.GridWord.Length);
                    if (lo < hi) return true;
                }
            }
            return false;
        }

        //нумерация по позициям
        private static void NumberWords(List<PlacedWord> placed)
        {
            //берем уникальные точки начала слов и сортируем
            var starts = placed
                .Select(p => (p.Row, p.Col))
                .Distinct()
                .OrderBy(x => x.Row).ThenBy(x => x.Col)
                .ToList();

            //координата -> номер 
            var map = starts.Select((pos, idx) => (pos, Number: idx + 1))
                            .ToDictionary(x => x.pos, x => x.Number);

            foreach (var p in placed)
                p.Number = map[(p.Row, p.Col)];
        }

        //пустая сетка с подчеркиваниями + список вопросов
        private static string RenderQuestion(List<PlacedWord> placed)
        {
            if (placed.Count == 0) return string.Empty;
            //находим границы сетки(минимумы)
            var minR = placed.Min(p => p.Row);
            var minC = placed.Min(p => p.Col);

            //находим максимумы
            int maxR = 0;
            int maxC = 0;
            foreach (var p in placed)
            {
                int lastRow, lastCol;
                if (p.Horizontal)
                {
                    lastRow = p.Row;
                    lastCol = p.Col + p.GridWord.Length - 1;
                }
                else
                {
                    lastRow = p.Row + p.GridWord.Length - 1;
                    lastCol = p.Col;
                }

                if (lastRow > maxR) maxR = lastRow;
                if (lastCol > maxC) maxC = lastCol;
            }
            var rows = maxR - minR + 1;
            var cols = maxC - minC + 1;

            //пустая сетка из пробелов
            var grid = new char[rows, cols];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    grid[r, c] = ' ';

            //отмечаем клетки слов подчеркиваниями
            foreach (var p in placed)
            {
                for (int i = 0; i < p.GridWord.Length; i++)
                {
                    int r, c;
                    if (p.Horizontal)
                    {
                        r = p.Row;
                        c = p.Col + i;
                    }
                    else
                    {
                        r = p.Row + i;
                        c = p.Col;
                    }

                    grid[r - minR, c - minC] = '_';
                }
            }

            //выводим сетку
            var sb = new StringBuilder();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                    sb.Append(grid[r, c]).Append(' ');
                sb.AppendLine();
            }

            //вопросы: сначала по горизонтали, потом по вертикали
            sb.AppendLine();
            AppendClues(sb, placed, horizontal: true);
            AppendClues(sb, placed, horizontal: false);
            return sb.ToString();
        }

        //выводим вопросы для направления(гориз или верт)
        private static void AppendClues(StringBuilder sb, List<PlacedWord> placed, bool horizontal)
        {
            //отбираем слова нужной ориентации и сортируем по номеру
            var list = placed.Where(p => p.Horizontal == horizontal)
                             .OrderBy(p => p.Number).ToList();
            if (list.Count == 0) return;

            sb.AppendLine(horizontal ? "По горизонтали:" : "По вертикали:");
            foreach (var p in list)
                sb.AppendLine($"{p.Number}. {p.Definition}");
        }

        //ответы: номер, направление, слово, определение
        private static string RenderAnswers(List<PlacedWord> placed)
        {
            var sb = new StringBuilder("Ответы:");
            sb.AppendLine();
            foreach (var p in placed.OrderBy(p => p.Number).ThenBy(p => !p.Horizontal))
            {
                //заменила стрелки на текст
                string direction = p.Horizontal ? "(по горизонтали)" : "(по вертикали)";
                sb.AppendLine($"{p.Number} {direction} {p.Word} — {p.Definition}");
            }
            return sb.ToString();
        }
    }
}