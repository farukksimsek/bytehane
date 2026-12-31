using System;
using System.Collections.Generic;
using UnityEngine;

namespace RigRepair
{
    public class AudioLibrary : ScriptableObject
    {
        [Serializable] public class Entry { public string id; public AudioClip clip; public float volume = 1; }
        public List<Entry> entries = new();
        public Entry Find(string id) => entries.Find(e => e.id == id);
    }
}
