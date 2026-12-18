using System;
using UnityEngine;
namespace Littoral.AnimationLab {
[CreateAssetMenu(menuName="Littoral/Animation Lab Library")]
public sealed class LabLibrary : ScriptableObject {
    public GameObject productionPrefab;
    public Font font;
    public TMPro.TMP_FontAsset fontAsset;
    public Material debugMaterial;
    public MatchSettings productionSettings;
    public Entry[] entries=Array.Empty<Entry>();
    public Requirement[] requirements=Array.Empty<Requirement>();
    [Serializable] public sealed class Entry {
        public string id,path,group,productionAction,productionSegment;
        public AnimationClip original,refined;
        public string DisplayName=>string.IsNullOrEmpty(path)?(original?original.name:""):System.IO.Path.GetFileNameWithoutExtension(path);
        public bool directionFields;
        public string auditStatus,notes;
    }
    [Serializable] public sealed class Requirement {public string group,label; public string[] clipIds;}
}
}
