using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;

namespace EducationalTaskGenerator.UI
{
    public class TopicInputValidator
    {
        public const int MaxWordLength = 50;
        public const int MaxDefinitionLength = 300;
        public const int MaxTopicNameLength = 80;

        public string ValidateNewTopicName(string topicName, IEnumerable<string> existingNames, out string errorTitle)
        {
            errorTitle = "Ошибка";

            if (string.IsNullOrEmpty(topicName))
                return "Введите название темы!";

            if (topicName.Length > MaxTopicNameLength)
            {
                errorTitle = "Ограничение длины";
                return $"Название темы слишком длинное!\n\nМаксимальная длина — {MaxTopicNameLength} символов (сейчас: {topicName.Length})";
            }

            foreach (string existingName in existingNames)
            {
                if (string.Equals(existingName.Trim(), topicName, StringComparison.OrdinalIgnoreCase))
                {
                    errorTitle = "Дубликат темы";
                    return $"Тема «{topicName}» уже существует в этом предмете!";
                }
            }

            return null;
        }

        public string ValidateTerm(string word, string definition, IEnumerable<Term> existingTerms, Term editedTerm, out string errorTitle)
        {
            errorTitle = "Ошибка";

            if (string.IsNullOrEmpty(word) || string.IsNullOrEmpty(definition))
                return "Заполните оба поля!";

            if (word.Length > MaxWordLength || definition.Length > MaxDefinitionLength)
            {
                errorTitle = "Ограничение длины";
                return $"Слишком длинный текст!\n\nТермин не должен превышать {MaxWordLength} символов (сейчас: {word.Length}), " +
                       $"а определение — {MaxDefinitionLength} символов (сейчас: {definition.Length})";
            }

            foreach (Term item in existingTerms)
            {
                if (item == editedTerm)
                    continue;

                if (string.Equals(item.Word, word, StringComparison.OrdinalIgnoreCase))
                {
                    errorTitle = "Дубликат";
                    return "Такое слово уже есть в этой теме!";
                }
            }

            return null;
        }
    }
}