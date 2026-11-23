using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Didactic
{
    public class TaskGenerationService
    {
        private readonly IDataRepository _repository;
        private readonly Random _random;

        public TaskGenerationService(IDataRepository repository, Random? random = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _random = random ?? new Random();
        }

        //метод принимает настройки, достает данные и создает N вариантов задания
        public List<GeneratedTask> GenerateTasks(TaskConfiguration config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            if (config.VariantsCount < 1)
                throw new ArgumentException("Количество вариантов должно быть не меньше 1.", nameof(config));

            //получаем все темы для выбранного класса и предмета из репозитория
            var topics = _repository.GetTopics(config.Grade, config.Subject);
            if (topics == null || topics.Count == 0)
                throw new InvalidOperationException($"Для класса {config.Grade} и предмета «{config.Subject}» не найдено ни одной темы.");

            //ищем тему, которую выбрал учитель (сравниваем названия без учета регистра)
            Topic mainTopic = null;
            foreach (var t in topics)
            {
                if (string.Equals(t.Name, config.Topic, StringComparison.OrdinalIgnoreCase))
                {
                    mainTopic = t;
                    break;
                }
            }

            if (mainTopic == null)
                throw new InvalidOperationException($"Тема «{config.Topic}» не найдена.");

            //готовим список «своих» слов (нужно для «найди лишнее»)
            //делаем это 1 раз до цикла
            List<string> categoryWords = null;
            if (string.Equals(config.TaskType, "OddOneOut", StringComparison.OrdinalIgnoreCase))
            {
                categoryWords = new List<string>();
                foreach (var t in mainTopic.Terms)
                    categoryWords.Add(t.Word);
            }

            //генерируем нужное колво вариантов задания
            var result = new List<GeneratedTask>();
            for (int i = 0; i < config.VariantsCount; i++)
            {
                //для каждого вар мы заново выбираем случ лишнее слово, чтобы они не были одинаковыми
                Topic preparedTopic = mainTopic;
                if (string.Equals(config.TaskType, "OddOneOut", StringComparison.OrdinalIgnoreCase))
                {
                    preparedTopic = PrepareOddOneOutTopic(mainTopic, topics);
                }

                ITaskGenerator generator = CreateGenerator(config.TaskType, categoryWords);
                //запускаем генерацию(если понятий не хватает, ошибка)
                GeneratedTask task = generator.Generate(preparedTopic);
                task.VariantNumber = i + 1; //номер вар
                result.Add(task);
            }
            return result;
        }

        private ITaskGenerator CreateGenerator(string type, List<string> categoryWords)
        {
            if (string.Equals(type, "Crossword", StringComparison.OrdinalIgnoreCase))
                return new CrosswordGenerator(_random);

            //if (string.Equals(type, "Matching", StringComparison.OrdinalIgnoreCase))
            //    return new MatchingGenerator(_random);

            if (string.Equals(type, "OddOneOut", StringComparison.OrdinalIgnoreCase))
                return new OddOneOutGenerator(categoryWords, _random);

            throw new NotSupportedException($"Тип задания «{type}» не поддерживается.");
        }

        //cоздаем тему для «найди лишнее»
        private Topic PrepareOddOneOutTopic(Topic mainTopic, List<Topic> allTopics)
        {
            //запоминаем слова основной темы, чтобы не взять из другой такое же слово
            var mainWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in mainTopic.Terms)
                mainWords.Add(t.Word);

            //собираем все подходящие «чужие» понятия из других тем
            var others = new List<Term>();
            foreach (var topic in allTopics)
            {
                //пропускаем ту же самую тему
                if (string.Equals(topic.Name, mainTopic.Name, StringComparison.OrdinalIgnoreCase))
                    continue;
                foreach (var term in topic.Terms)
                {
                    //нам нужны только понятия, у которых есть слово и определение
                    if (string.IsNullOrWhiteSpace(term.Word)) continue;
                    if (string.IsNullOrWhiteSpace(term.Definition)) continue;
                    if (mainWords.Contains(term.Word)) continue; //и которые не дублируют слова из основной темы
                    others.Add(term);
                }
            }
            if (others.Count == 0)
                throw new InvalidOperationException("Для задания «Найди лишнее» нужна хотя бы ещё одна тема с понятиями, " + "не совпадающими с выбранной.");

            //выбираем 1 случайное чужое понятие
            var distractor = others[_random.Next(others.Count)];
            var composite = new Topic //cобираем новую тему
            {
                Grade = mainTopic.Grade,
                Subject = mainTopic.Subject,
                Name = mainTopic.Name,
                Terms = new List<Term>()
            };
            //копируем свои понятия
            foreach (var t in mainTopic.Terms)
                composite.Terms.Add(t);
            composite.Terms.Add(distractor); //добавляем одно лишнее
            return composite;
        }
    }
}