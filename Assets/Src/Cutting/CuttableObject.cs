using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cutting
{
    public class CuttableObject : MonoBehaviour
    {
        public bool IsFading { get; set; }

        public SweetEntry contentItem;

        public List<SweetEntry> contentItems = new List<SweetEntry>();
    }
}
