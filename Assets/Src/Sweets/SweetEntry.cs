using System;
using System.Collections.Generic;
using UnityEngine;
using Sweets;

[Serializable]
public class SweetEntry
{
    public string itemId;
    public string itemName;

    public Sprite sprNormal;
    public Sprite sprOutline;

    public bool isAllowed = true;

    public Sweets.DaySchedule.Category category;

    public string ItemId
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(itemId)) return itemId;

            string key = sprNormal != null ? sprNormal.name.Trim().ToLowerInvariant() : string.Empty;
            int suffix = key.LastIndexOf('_');
            if (suffix > 0 && int.TryParse(key.Substring(suffix + 1), out _))
            {
                key = key.Substring(0, suffix);
            }

            return key;
        }
    }

    public string DisplayName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(itemName)) return itemName;

            string raw = sprNormal != null ? sprNormal.name : "предмет";
            return Localize(raw);
        }
    }

    private static readonly Dictionary<string, string> RussianNames = new Dictionary<string, string>
    {
        { "ginger_candy", "Имбирная конфета" },
        { "candy", "Конфета" },
        { "cola", "Кола" },
        { "chips", "Чипсы" },
        { "cup", "Стакан" },
        { "termos", "Термос" },
        { "radio", "Радио" },
        { "sock", "Носок" },
        { "shoe", "Обувь" },
        { "brush", "Щётка" },
        { "trash", "Мусор" },
        { "slide", "Слайд" },
        { "trainer", "Кроссовок" }
    };

    private static string Localize(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "предмет";

        string key = raw.Trim().ToLowerInvariant();
        if (RussianNames.TryGetValue(key, out string localized)) return localized;

        int suffix = key.LastIndexOf('_');
        if (suffix > 0
            && int.TryParse(key.Substring(suffix + 1), out _)
            && RussianNames.TryGetValue(key.Substring(0, suffix), out localized))
        {
            return localized;
        }

        return raw.Replace('_', ' ');
    }
}
