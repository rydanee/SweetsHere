using System;
using UnityEngine;

namespace Content
{
    [Serializable]
    public class ContentRoot
    {
        public int version;
        public ItemData[] items;
        public DayData[] days;
        public ViolationData violations;
        public MessageData messages;
    }

    [Serializable]
    public class ItemData
    {
        public string id;
        public string displayName;
        public string category;
        public bool isAllowed;
        public string[] aliases;
        public bool isContainer;
        public string hiddenSweetId;
    }

    [Serializable]
    public class LimitData
    {
        public string id;
        public int value;
    }

    [Serializable]
    public class DayData
    {
        public int day;
        public int guestsMin;
        public int guestsMax;
        public int itemsMin;
        public int itemsMax;
        public int containersMin;
        public int containersMax;
        public float hideChance;
        public string[] spawnPool;
        public LimitData[] limits;
        public int minLooseSugar;
        public int minContainers;
        public string bossMessage;
        public string[] newStickers;
    }

    [Serializable]
    public class ViolationData
    {
        public float sugarChance;
        public float limitBreakChance;
        public float excessAllowedChance;
    }

    [Serializable]
    public class MessageData
    {
        public string forbiddenLeft;
        public string allowedRemoved;
        public string limitRemoved;
        public string limitLeft;
    }

    public static class ContentData
    {
        public static ContentRoot Load()
        {
            TextAsset asset = Resources.Load<TextAsset>("Content/game_content");

            ContentRoot root = JsonUtility.FromJson<ContentRoot>(asset.text);
            return root ?? Empty();
        }

        private static ContentRoot Empty()
        {
            return new ContentRoot
            {
                items = Array.Empty<ItemData>(),
                days = Array.Empty<DayData>(),
                violations = new ViolationData(),
                messages = new MessageData()
            };
        }
    }
}
