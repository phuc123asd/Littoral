using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.Build;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;
namespace Littoral.Editor {
// Applies only to the dedicated single-scene player build. The beach uses a flat mesh,
// one soft-shadow sun with cascades, linear fog, no baked lights and no crossfading LODs.
public sealed class CourtShaderVariants:IPreprocessShaders {
    public int callbackOrder=>10000;
    public void OnProcessShader(Shader shader,ShaderSnippetData snippet,IList<ShaderCompilerData> data){
        if(!SessionState.GetBool("Littoral.Standalone",false)||data.Count==0)return;
        if(shader.name.Contains("TerrainEngine/") || shader.name.StartsWith("Hidden/Terrain/") || shader.name.Contains("SpeedTree")){
            data.Clear();return;
        }
        if(shader.name!="Universal Render Pipeline/Lit"||snippet.passName!="ForwardLit")return;
        var variants=data.Select(d=>new HashSet<string>(d.shaderKeywordSet.GetShaderKeywords().Select(k=>k.name))).ToArray();
        var keep=Enumerable.Range(0,data.Count).ToList();
        void Prefer(string keyword,bool value){
            var matching=keep.Where(i=>variants[i].Contains(keyword)==value).ToList();
            if(matching.Count>0)keep=matching;
        }
        foreach(var k in new[]{"LIGHTMAP_ON","DYNAMICLIGHTMAP_ON","_LIGHT_COOKIES","_ADDITIONAL_LIGHT_SHADOWS","LOD_FADE_CROSSFADE","_SCREEN_SPACE_REFLECTION","_SCREEN_SPACE_IRRADIANCE","_LIGHT_LAYERS","_WRITE_RENDERING_LAYERS"})Prefer(k,false);
        foreach(var k in new[]{"_CLUSTER_LIGHT_LOOP","_MAIN_LIGHT_SHADOWS_CASCADE","_SHADOWS_SOFT","_SCREEN_SPACE_OCCLUSION","FOG_LINEAR"})Prefer(k,true);
        Debug.Log("LITTORAL "+snippet.shaderType+" retained "+keep.Count+" / "+data.Count+" "+string.Join(" ",variants[keep[0]]));
        for(int j=data.Count-1;j>=0;j--)if(!keep.Contains(j))data.RemoveAt(j);
    }
}}
