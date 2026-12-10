using System.Text;
using UnityEditor;
using UnityEngine;

public static class ProjectAuditInspector
{
    public static void InspectAssets()
    {
        StringBuilder sb = new StringBuilder();
        string fbxPath = "Assets/_ImportedAssets/Industrial/Industrial_exterior_v2/Models/IndustrialHorror_PS_like.fbx";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            sb.AppendLine("FBX NOT FOUND");
        }
        else
        {
            sb.AppendLine("=== IndustrialHorror_PS_like.fbx ===");
            foreach (Transform child in fbx.GetComponentsInChildren<Transform>(true))
            {
                MeshFilter mf = child.GetComponent<MeshFilter>();
                MeshRenderer mr = child.GetComponent<MeshRenderer>();
                string meshInfo = mf != null && mf.sharedMesh != null
                    ? $"Mesh={mf.sharedMesh.name} verts={mf.sharedMesh.vertexCount} bounds={mf.sharedMesh.bounds.size} center={mf.sharedMesh.bounds.center}"
                    : "no mesh";
                string matInfo = mr != null && mr.sharedMaterial != null
                    ? $"Mat={mr.sharedMaterial.name} Shader={mr.sharedMaterial.shader.name}"
                    : "no mat";
                sb.AppendLine($"  {child.name} | pos={child.localPosition} rot={child.localEulerAngles} scale={child.localScale} | {meshInfo} | {matInfo}");
            }
        }

        string[] monsterPaths =
        {
            "Assets/_ImportedAssets/Demon Horror Creature with Weapon/Prefabs/Demon_default.prefab",
            "Assets/_ImportedAssets/Zombie_Mutant/prefab/SKM_Zombie_Mutant.prefab",
            "Assets/_ImportedAssets/MonsterMutant 7/Prefab/Base mesh MonsterMutant7 skin2.prefab",
            "Assets/_ImportedAssets/Cursed Priest/Prefab/Priest.prefab"
        };

        sb.AppendLine("=== Monster Prefabs ===");
        foreach (string path in monsterPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                sb.AppendLine($"MISSING: {path}");
                continue;
            }

            GameObject inst = Object.Instantiate(prefab);
            Animator[] anims = inst.GetComponentsInChildren<Animator>(true);
            Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
            Bounds b = new Bounds();
            bool hasBounds = false;
            foreach (Renderer r in rends)
            {
                if (!hasBounds) { b = r.bounds; hasBounds = true; }
                else b.Encapsulate(r.bounds);
                foreach (Material m in r.sharedMaterials)
                {
                    sb.AppendLine($"  {prefab.name} renderer={r.name} mat={(m != null ? m.name : "null")} shader={(m != null && m.shader != null ? m.shader.name : "null")}");
                }
            }
            sb.AppendLine($"Prefab={prefab.name} animators={anims.Length} ctrl={(anims.Length > 0 && anims[0].runtimeAnimatorController != null ? anims[0].runtimeAnimatorController.name : "none")} boundsCenter={b.center} boundsSize={b.size} boundsMinY={b.min.y}");
            Object.DestroyImmediate(inst);
        }

        Debug.Log(sb.ToString());
    }
}
