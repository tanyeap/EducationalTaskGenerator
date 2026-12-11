using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EducationalTaskGenerator.Didactic
{
    public sealed class CrosswordGridBuilder
    {
        private const int AnchorPool = 3; //из 3 самых длинных слов выбираем 1
        private readonly Random _random;

        public CrosswordGridBuilder(Random? random = null)
        {
            _random = random ?? new Random();
        }

        // Строит список размещённых слов с координатами и номерами
        public List<PlacedWord> Build(List<Term> terms)
        {
            // Выбираем одно из самых длинных слов в качестве стартового якоря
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

            //остальные по длине с небольшим разбросом
            var rest = terms
                .Where(t => !ReferenceEquals(t, anchor))
                .OrderByDescending(t => t.Word.Length + _random.Next(-2, 3)) //добавила случ разброс к длине слова при сортировке
                .ToList();

            foreach (var t in rest)
            {
                var candidate = TryFindPlacement(t.Word.ToUpperInvariant(), placed, cells); //пытаемся встроить слово, ищем пересечение
                if (candidate is null) continue;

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
        private void Place(PlacedWord w, Dictionary<(int, int), char> cells)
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
        private PlacedWord? TryFindPlacement(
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
                            candidate = new PlacedWord //ставим новое слово вертикал
                            {
                                GridWord = upperWord,
                                Horizontal = false,
                                Row = anchorRow - j,
                                Col = anchorCol
                            };
                        }
                        else
                        {
                            candidate = new PlacedWord //ставим новое слово гориз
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
        private bool CanPlace(PlacedWord w, Dictionary<(int, int), char> cells)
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
        private bool HasSameDirectionOverlap(PlacedWord candidate, List<PlacedWord> placed)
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

        //нумерация стартовые позиции сверху вниз,слева направо
        private void NumberWords(List<PlacedWord> placed)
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
    }
}