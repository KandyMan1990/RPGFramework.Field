using System.IO;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>
    /// Two fields' prefabs saved in a folder of their own, as Unity follows what a prefab uses only through saved assets:
    /// both drawing with one picture's material, whose shader has a version with fog in it and one without.
    /// </summary>
    internal sealed class SavedFields
    {
        private const string PARENT = "Assets";
        private const string FOLDER = "FieldSharingTests";
        private const string PATH   = PARENT + "/" + FOLDER;

        internal const string FOG = "FIELD_FOG";

        private const string SHADER = "Shader \"Hidden/RPGFramework/FieldSharingTests\" { Properties { _MainTex (\"Picture\", 2D) = \"white\" {} } SubShader { Pass { HLSLPROGRAM\n" +
                                      "#pragma vertex Vertex\n#pragma fragment Fragment\n#pragma shader_feature_local " + FOG + "\n" +
                                      "float4 Vertex(float4 position : POSITION) : SV_POSITION { return position; }\n" +
                                      "float4 Fragment() : SV_Target { return 1; }\nENDHLSL } } }\n";

        internal GameObject Town     { get; }
        internal GameObject Cave     { get; }
        internal Material   Clear    { get; }
        internal Material   Foggy    { get; }
        internal string     Shader   { get; }
        internal string     Material { get; }
        internal string     Picture  { get; }
        internal string     Folder   => PATH;

        internal SavedFields()
        {
            AssetDatabase.DeleteAsset(PATH);
            AssetDatabase.CreateFolder(PARENT, FOLDER);

            string shaderPath = $"{PATH}/Flat.shader";

            File.WriteAllText(shaderPath, SHADER);
            AssetDatabase.ImportAsset(shaderPath);

            Shader    shader  = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            Texture2D picture = new Texture2D(4, 4);

            Picture  = Save(picture, "Picture.asset");
            Clear    = new Material(shader) { mainTexture = picture };
            Material = Save(Clear, "Clear.mat");
            Foggy    = new Material(shader) { mainTexture = picture };
            Save(Foggy, "Foggy.mat");
            Foggy.EnableKeyword(FOG);
            AssetDatabase.SaveAssetIfDirty(Foggy);

            Shader = AssetDatabase.AssetPathToGUID(shaderPath);
            Town   = SaveField("Town", Clear);
            Cave   = SaveField("Cave", Clear);
        }

        internal void Delete() => AssetDatabase.DeleteAsset(PATH);

        private static string Save(Object asset, string name)
        {
            string path = $"{PATH}/{name}";

            AssetDatabase.CreateAsset(asset, path);

            return AssetDatabase.AssetPathToGUID(path);
        }

        private static GameObject SaveField(string name, Material material)
        {
            GameObject field = new GameObject(name);

            field.AddComponent<MeshRenderer>().sharedMaterial = material;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(field, $"{PATH}/{name}.prefab");

            Object.DestroyImmediate(field);

            return prefab;
        }
    }
}
