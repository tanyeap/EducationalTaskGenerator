using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EducationalTaskGenerator.Didactic
{
    //вычисление границ сетки и форматир вопросов
    public sealed class CrosswordFormatter
    {
        //вычисляет смещение левого верхнего угла и общие размеры сетки
        public (int MinR, int MinC, int Rows, int Cols) GetBounds(List<PlacedWord> placed)
        {
            int minR = placed[0].Row;
            int minC = placed[0].Col;
            int maxR = 0;
            int maxC = 0;

            foreach (var p in placed)
            {
                if (p.Row < minR) minR = p.Row;
                if (p.Col < minC) minC = p.Col;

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
            return (minR, minC, maxR - minR + 1, maxC - minC + 1);
        }

        //создаем матрицу для PDF(null - пустая клетка, "" - клетка слова, "1" - старт слова)
        public string?[,] BuildGridArray(List<PlacedWord> placed)
        {
            var (minR, minC, rows, cols) = GetBounds(placed);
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
        public List<string> BuildCluesList(List<PlacedWord> placed, bool horizontal)
        {
            var list = placed.Where(p => p.Horizontal == horizontal).OrderBy(p => p.Number).ToList();
            var clues = new List<string>();
            foreach (var p in list)
            {
                clues.Add($"{p.Number}. {p.Definition}");
            }
            return clues;
        }

        //пустая сетка с подчеркиваниями + список вопросов
        public string RenderQuestion(List<PlacedWord> placed)
        {
            if (placed.Count == 0) return string.Empty;
            var (minR, minC, rows, cols) = GetBounds(placed);

            //заполняем поле пробелами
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

        //ответы: номер, направление, слово, определение
        public string RenderAnswers(List<PlacedWord> placed)
        {
            var sb = new StringBuilder("Ответы:");
            sb.AppendLine();
            foreach (var p in placed.OrderBy(p => p.Number).ThenBy(p => !p.Horizontal))
            {
                string direction = p.Horizontal ? "(по горизонтали)" : "(по вертикали)";
                sb.AppendLine($"{p.Number} {direction} {p.Word} — {p.Definition}");
            }
            return sb.ToString();
        }

        //выводим вопросы для направления(гориз или верт)
        private void AppendClues(StringBuilder sb, List<PlacedWord> placed, bool horizontal)
        {
            //отбираем слова нужной ориентации и сортируем по номеру
            var list = placed.Where(p => p.Horizontal == horizontal)
                             .OrderBy(p => p.Number).ToList();
            if (list.Count == 0) return;

            sb.AppendLine(horizontal ? "По горизонтали:" : "По вертикали:");
            foreach (var p in list)
                sb.AppendLine($"{p.Number}. {p.Definition}");
        }
    }
}