using System.Text.Json;

namespace EducationalTaskGenerator.Management
{
    public static class JsonSettings
    {
        // Настройки для JSON-файлов. 
        public static readonly JsonSerializerOptions DefaultOptions = new()
        {
            //поля в JSON могут быть написанными с маленькой или большой буквы
            PropertyNameCaseInsensitive = true,
            //пропускаем в JSON комментарии
            ReadCommentHandling = JsonCommentHandling.Skip,
            //разрешаем висячие запятые в конце списков
            AllowTrailingCommas = true
        };
    }
}