using System;
using System.Collections.Generic;
using System.Linq;
using Serilog.Core;
using Serilog.Events;

namespace DigitalWallet.API.Logging;

public sealed class SensitiveDataMaskingEnricher : ILogEventEnricher
{
    private const string MaskedValue = "***MASKED***";

    private static readonly string[] _sensitiveKeywords =
    [
        "password",
        "token",
        "authorization",
        "secret",
        "apikey",
        "api_key",
        "credential",
        "cookie",
        "cvv",
        "pin"
    ];

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        foreach (var property in logEvent.Properties.ToList())
        {
            if (IsSensitiveKey(property.Key))
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(property.Key, new ScalarValue(MaskedValue)));
                continue;
            }

            if (TryMaskValue(property.Value, out var maskedValue))
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(property.Key, maskedValue));
            }
        }
    }

    private static bool IsSensitiveKey(string key) =>
        _sensitiveKeywords.Any(keyword => key.Contains(keyword, StringComparison.OrdinalIgnoreCase));

    private static bool TryMaskValue(LogEventPropertyValue value, out LogEventPropertyValue maskedValue)
    {
        switch (value)
        {
            case StructureValue structure:
                var structureChanged = false;
                var updatedProperties = new List<LogEventProperty>(structure.Properties.Count);

                foreach (var prop in structure.Properties)
                {
                    if (IsSensitiveKey(prop.Name))
                    {
                        updatedProperties.Add(new LogEventProperty(prop.Name, new ScalarValue(MaskedValue)));
                        structureChanged = true;
                    }
                    else if (TryMaskValue(prop.Value, out var nestedMasked))
                    {
                        updatedProperties.Add(new LogEventProperty(prop.Name, nestedMasked));
                        structureChanged = true;
                    }
                    else
                    {
                        updatedProperties.Add(prop);
                    }
                }

                if (structureChanged)
                {
                    maskedValue = new StructureValue(updatedProperties, structure.TypeTag);
                    return true;
                }

                break;

            case DictionaryValue dictionary:
                var dictChanged = false;
                var updatedElements = new List<KeyValuePair<ScalarValue, LogEventPropertyValue>>(dictionary.Elements.Count);

                foreach (var kvp in dictionary.Elements)
                {
                    var keyText = kvp.Key.Value?.ToString() ?? string.Empty;
                    if (IsSensitiveKey(keyText))
                    {
                        updatedElements.Add(new KeyValuePair<ScalarValue, LogEventPropertyValue>(kvp.Key, new ScalarValue(MaskedValue)));
                        dictChanged = true;
                    }
                    else if (TryMaskValue(kvp.Value, out var nestedMasked))
                    {
                        updatedElements.Add(new KeyValuePair<ScalarValue, LogEventPropertyValue>(kvp.Key, nestedMasked));
                        dictChanged = true;
                    }
                    else
                    {
                        updatedElements.Add(kvp);
                    }
                }

                if (dictChanged)
                {
                    maskedValue = new DictionaryValue(updatedElements);
                    return true;
                }

                break;

            case SequenceValue sequence:
                var seqChanged = false;
                var updatedSeq = new List<LogEventPropertyValue>(sequence.Elements.Count);

                foreach (var element in sequence.Elements)
                {
                    if (TryMaskValue(element, out var nestedMasked))
                    {
                        updatedSeq.Add(nestedMasked);
                        seqChanged = true;
                    }
                    else
                    {
                        updatedSeq.Add(element);
                    }
                }

                if (seqChanged)
                {
                    maskedValue = new SequenceValue(updatedSeq);
                    return true;
                }

                break;
        }

        maskedValue = value;
        return false;
    }
}