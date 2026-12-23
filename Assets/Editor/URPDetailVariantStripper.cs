using System;
using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace BridgeViz.EditorTools
{
    /// <summary>
    /// 项目只使用 URP Lit 的基础 PBR + 主光阴影 + 额外点光 + 指数雾。
    /// 批处理环境里 URP 自带的变体剔除会因缺失 FilmGrain 贴图抛异常，导致 URP Lit 编译 6 万多个变体。
    /// 这里显式保留场景需要的组合，把构建时间从数小时压回一分钟级。
    /// </summary>
    public class URPDetailVariantStripper : IPreprocessShaders
    {
        private static readonly HashSet<string> Allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            "EMISSION",
            "MAIN_LIGHT_SHADOWS",
            "MAIN_LIGHT_SHADOWS_CASCADE",
            "MAIN_LIGHT_SHADOWS_SCREEN",
            "ADDITIONAL_LIGHTS",
            "ADDITIONAL_LIGHT_SHADOWS",
            "SHADOWS_SOFT",
            "SHADOWS_SOFT_LOW",
            "SHADOWS_SOFT_MEDIUM",
            "SHADOWS_SOFT_HIGH",
            "CASTING_PUNCTUAL_LIGHT_SHADOW",
            "FOG_LINEAR",
            "FOG_EXP",
            "FOG_EXP2",
            "RECEIVE_SHADOWS_OFF",
            "SPECULARHIGHLIGHTS_OFF",
            "ENVIRONMENTREFLECTIONS_OFF",
            "LOD_FADE_CROSSFADE"
        };

        public int callbackOrder => 200;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader == null || shader.name != "Universal Render Pipeline/Lit") return;
            if (data == null || data.Count == 0) return;

            int before = data.Count;
            for (int i = data.Count - 1; i >= 0; i--)
            {
                bool keep = true;
                var keywords = data[i].shaderKeywordSet.GetShaderKeywords();
                for (int k = 0; k < keywords.Length; k++)
                {
                    string name = keywords[k].name;
                    if (string.IsNullOrEmpty(name)) continue;
                    if (name[0] == '_') name = name.Substring(1);
                    if (!Allowed.Contains(name))
                    {
                        keep = false;
                        break;
                    }
                }
                if (!keep) data.RemoveAt(i);
            }
            Debug.Log("[URPStrip] " + snippet.passType + "/" + snippet.shaderType +
                      " kept=" + data.Count + " removed=" + (before - data.Count));
        }
    }
}