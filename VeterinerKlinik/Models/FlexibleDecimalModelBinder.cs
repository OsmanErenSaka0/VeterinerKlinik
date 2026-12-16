using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinik.Models
{
    // Türkçe (virgül) ve HTML5 number (nokta) ondalık biçimlerinin her ikisini de güvenle bağlar.
    public class FlexibleDecimalModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (valueProviderResult == ValueProviderResult.None)
            {
                return Task.CompletedTask;
            }

            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueProviderResult);
            var rawValue = valueProviderResult.FirstValue?.Trim();

            if (string.IsNullOrEmpty(rawValue))
            {
                if (Nullable.GetUnderlyingType(bindingContext.ModelType) != null)
                {
                    bindingContext.Result = ModelBindingResult.Success(null);
                }

                return Task.CompletedTask;
            }

            // Hem nokta hem virgül içeren değerlerde son ayırıcıyı ondalık kabul et.
            var normalized = NormalizeDecimalText(rawValue);
            if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
            {
                bindingContext.Result = ModelBindingResult.Success(parsed);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(
                    bindingContext.ModelName,
                    "Lütfen geçerli bir sayısal değer giriniz.");
            }

            return Task.CompletedTask;
        }

        private static string NormalizeDecimalText(string text)
        {
            text = text.Replace(" ", string.Empty);
            var sonNokta = text.LastIndexOf('.');
            var sonVirgul = text.LastIndexOf(',');

            if (sonNokta >= 0 && sonVirgul >= 0)
            {
                return sonVirgul > sonNokta
                    ? text.Replace(".", string.Empty).Replace(',', '.')
                    : text.Replace(",", string.Empty);
            }

            if (sonVirgul >= 0)
            {
                return text.Replace(',', '.');
            }

            return text;
        }
    }

    public class FlexibleDecimalModelBinderProvider : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext context)
        {
            var modelType = context.Metadata.ModelType;
            if (modelType == typeof(decimal) || modelType == typeof(decimal?))
            {
                return new FlexibleDecimalModelBinder();
            }

            return null;
        }
    }
}
