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
            //загружаем тему
            Topic mainTopic = LoadValidatedTopic(config);

            List<string> categoryWords = new List<string>();        //слова из основной темы
            List<Topic> allTopics = new List<Topic>();              //все темы класса и предмета

            if (string.Equals(config.TaskType, "OddOneOut", StringComparison.OrdinalIgnoreCase))
            {
                categoryWords = mainTopic.Terms.Select(t => t.Word).ToList();
                allTopics = _repository.GetTopics(config.Grade, config.Subject);
            }
            //список со всеми вариантами задания
            var result = new List<GeneratedTask>();
            //создаем нужное количество вариантов
            for (int i = 0; i < config.VariantsCount; i++)
            {
                Topic preparedTopic = string.Equals(config.TaskType, "OddOneOut", StringComparison.OrdinalIgnoreCase)
                    ? PrepareOddOneOutTopic(mainTopic, allTopics)
                    : mainTopic;

                //выбираем генератор по нужный тип задания
                ITaskGenerator generator = CreateGenerator(config.TaskType, categoryWords);
                //создаем один вариант
                GeneratedTask task = generator.Generate(preparedTopic);
                task.VariantNumber = i + 1;     //подставляем номер варианта
                result.Add(task);
            }

            return result;
        }
        //проверяем настройки и находим нужную тему в репозитории
        private Topic LoadValidatedTopic(TaskConfiguration config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            if (config.VariantsCount < 1)
                throw new ArgumentException("Количество вариантов должно быть не меньше 1", nameof(config));

            //получаем список тем для класса и предмета
            var topics = _repository.GetTopics(config.Grade, config.Subject);
            if (topics == null || topics.Count == 0)
                throw new InvalidOperationException($"Для класса {config.Grade} и предмета «{config.Subject}» не найдено ни одной темы");

            //ищем определенную тему по названию
            Topic? mainTopic = _repository.GetTopic(config.Grade, config.Subject, config.Topic);
            if (mainTopic == null)
                throw new InvalidOperationException($"Тема «{config.Topic}» не найдена");

            return mainTopic;
        }

        private ITaskGenerator CreateGenerator(string type, List<string> categoryWords)
        {
            if (string.Equals(type, "Crossword", StringComparison.OrdinalIgnoreCase))
                return new CrosswordGenerator(_random);

            if (string.Equals(type, "Matching", StringComparison.OrdinalIgnoreCase))
                return new MatchingGenerator(_random);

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