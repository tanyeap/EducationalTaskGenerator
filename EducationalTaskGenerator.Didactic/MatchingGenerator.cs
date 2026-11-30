using System;
using System.Collections.Generic;
using System.Linq;
using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Didactic
{
    public class MatchingGenerator : ITaskGenerator
    {
        private readonly Random _random;
        public MatchingGenerator(Random random = null)
        {
            _random = random ?? new Random();
        }

        public GeneratedTask Generate(Topic topic)
        {
            return GenerateVariants(topic, 1)[0];
        }

        //метод генерирует несколько вариантов задания
        public List<GeneratedTask> GenerateVariants(Topic topic, int count)
        {
            if (topic == null)
                throw new ArgumentNullException(nameof(topic));

            if (topic.Terms == null || topic.Terms.Count < 2)
                throw new InvalidOperationException("В теме меньше 2 понятий");

            if (count < 1)
                throw new ArgumentException("Количество вариантов должно быть больше 0");

            // Перемешиваем общий пул терминов один раз, чтобы варианты различались
            List<Term> pool = Shuffle(topic.Terms);
            int poolIndex = 0;

            List<GeneratedTask> variants = new List<GeneratedTask>();

            for (int i = 1; i <= count; i++)
            {
                // Вычисляем, сколько терминов будет в одном варианте
                int termsPerVariant = Math.Min(6, topic.Terms.Count);
                List<Term> selectedTerms = new List<Term>(termsPerVariant);

                // Набираем нужное количество терминов для текущего варианта
                for (int k = 0; k < termsPerVariant; k++)
                {
                    // Если пул терминов закончился, 
                    // перемешиваем его заново, чтобы задания не повторялись
                    if (poolIndex >= pool.Count)
                    {
                        pool = Shuffle(topic.Terms);
                        poolIndex = 0;
                    }

                    // Берем очередной термин из пула и увеличиваем счетчик
                    selectedTerms.Add(pool[poolIndex++]);
                }

                // Собираем задание из выбранных терминов и добавляем в общий список
                GeneratedTask task = BuildTask(topic, selectedTerms, i);
                variants.Add(task);
            }

            return variants;
        }

        //метод собирает одно готовое задание
        private GeneratedTask BuildTask(Topic topic, List<Term> selectedTerms, int variantNumber)
        {
            //Берем слова из терминов
            List<string> concepts = selectedTerms.Select(t => t.Word).ToList();
            //Берем определения и перемешиваем их
            List<string> definitions = Shuffle(selectedTerms.Select(t => t.Definition).ToList());

            if (definitions.Count > 1 && definitions.SequenceEqual(selectedTerms.Select(t => t.Definition)))
            {
                string first = definitions[0];
                definitions.RemoveAt(0);
                definitions.Add(first);
            }

            //Формируем текстовый для PDF 
            List<string> contentLines = new List<string>();
            contentLines.AddRange(concepts);
            contentLines.Add("");
            contentLines.AddRange(definitions);

            //Формируем ответы
            List<string> answerLines = selectedTerms
                .Select(t => $"{t.Word} — {t.Definition}")
                .ToList();

            //Возвращаем готовое задание
            return new GeneratedTask
            {
                VariantNumber = variantNumber,
                Title = "Сопоставление понятий: " + topic.Name,
                Instructions = "Соотнесите понятия из левой колонки с определениями из правой.",
                MatchingLeftColumn = concepts,
                MatchingRightColumn = definitions,
                Content = string.Join(Environment.NewLine, contentLines),
                Answers = string.Join(Environment.NewLine, answerLines)
            };
        }

        // Метод для перемешивания списка
        // Проходит по списку с конца и меняет элементы местами со случайными.
        private List<T> Shuffle<T>(IEnumerable<T> source)
        {
            // Создаем копию списка, чтобы не менять оригинал
            List<T> list = new List<T>(source);

            for (int i = list.Count - 1; i > 0; i--)
            {
                // Выбираем случайный индекс от 0 до i
                int j = _random.Next(i + 1);

                // Меняем местами элемент i и элемент j
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
            return list;
        }
    }
}