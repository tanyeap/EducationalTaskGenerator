using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Didactic
{
    internal sealed class CrosswordGridBuilder
    {
        private readonly Random _random;

        public CrosswordGridBuilder(Random? random = null)
        {
            _random = random ?? new Random();
        }

        // Строит список размещённых слов с координатами и номерами
        public List<PlacedWord> Build(List<Term> terms)
        {
            var bestPlaced = new List<PlacedWord>();

            foreach (var anchor in terms)
            {
                var placed = BuildFromAnchor(anchor, terms);
                if (placed.Count > bestPlaced.Count)
                    bestPlaced = placed;

                if (bestPlaced.Count == terms.Count)
                    break;
            }

            NumberWords(bestPlaced);
            return bestPlaced;
        }

        private List<PlacedWord> BuildFromAnchor(Term anchor, List<Term> terms)
        {
            var placed = new List<PlacedWord>();
            var cells = new Dictionary<(int, int), char>();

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

            var remaining = terms
                .Where(t => !ReferenceEquals(t, anchor))
                .OrderByDescending(t => t.Word.Length + _random.Next(-2, 3))
                .ToList();

            PlaceRemainingWords(remaining, placed, cells);
            return placed;
        }

        private void PlaceRemainingWords(List<Term> remaining, List<PlacedWord> placed, Dictionary<(int, int), char> cells)
        {
            bool addedAny = true;
            while (addedAny && remaining.Count > 0)
            {
                addedAny = false;
                for (int i = remaining.Count - 1; i >= 0; i--)
                {
                    var term = remaining[i];
                    var candidate = TryFindPlacement(term.Word.ToUpperInvariant(), placed, cells);
                    if (candidate is null) continue;

                    candidate.Word = term.Word;
                    candidate.Definition = term.Definition;
                    Place(candidate, cells);
                    placed.Add(candidate);
                    remaining.RemoveAt(i);
                    addedAny = true;
                }
            }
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
            var candidates = CollectCandidates(upperWord, placed, cells);
            if (candidates.Count == 0)
                return null;

            return PickBalancedCandidate(candidates, placed);
        }

        private List<PlacedWord> CollectCandidates(
            string upperWord,
            List<PlacedWord> placed,
            Dictionary<(int, int), char> cells)
        {
            var candidates = new List<PlacedWord>();
            foreach (var anchor in placed) //перебираем все уже стоящие слова
            {
                for (int i = 0; i < anchor.GridWord.Length; i++)
                {
                    int anchorRow = anchor.Horizontal ? anchor.Row : anchor.Row + i;
                    int anchorCol = anchor.Horizontal ? anchor.Col + i : anchor.Col;
                    //и все буквы нового слова, ищем совпадение
                    for (int j = 0; j < upperWord.Length; j++)
                    {
                        if (!char.IsLetter(upperWord[j])) continue;

                        if (upperWord[j] != anchor.GridWord[i]) continue;
                        var candidate = new PlacedWord 
                        {
                            GridWord = upperWord,
                            Horizontal = !anchor.Horizontal,
                            Row = anchor.Horizontal ? anchorRow - j : anchorRow,
                            Col = anchor.Horizontal ? anchorCol : anchorCol - j
                        };
                        //проверяем, что слова не слипнутся
                        if (CanPlace(candidate, cells) && !HasSameDirectionOverlap(candidate, placed))
                            candidates.Add(candidate);
                    }
                }
            }
            return candidates;
        }

        private PlacedWord PickBalancedCandidate(List<PlacedWord> candidates, List<PlacedWord> placed)
        {
            int horizCount = placed.Count(p => p.Horizontal);
            int vertCount = placed.Count - horizCount;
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
                int r = w.Horizontal ? w.Row : w.Row + i;
                int c = w.Horizontal ? w.Col + i : w.Col;

                if (cells.TryGetValue((r, c), out var existing))
                {
                    if (existing != w.GridWord[i]) return false;
                    continue;
                }

                if (!HasFreeSideNeighbors(r, c, w.Horizontal, cells))
                    return false;
            }

            return !HasBlockedEnds(w, cells);
        }

        private bool HasFreeSideNeighbors(int r, int c, bool horizontal, Dictionary<(int, int), char> cells)
        {
            if (horizontal)
                return !cells.ContainsKey((r - 1, c)) && !cells.ContainsKey((r + 1, c));

            return !cells.ContainsKey((r, c - 1)) && !cells.ContainsKey((r, c + 1));
        }

        private bool HasBlockedEnds(PlacedWord w, Dictionary<(int, int), char> cells)
        {
            if (w.Horizontal)
                return cells.ContainsKey((w.Row, w.Col - 1)) || cells.ContainsKey((w.Row, w.Col + w.GridWord.Length));

            return cells.ContainsKey((w.Row - 1, w.Col)) || cells.ContainsKey((w.Row + w.GridWord.Length, w.Col));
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