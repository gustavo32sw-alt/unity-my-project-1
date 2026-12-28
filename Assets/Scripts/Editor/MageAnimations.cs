using System.Linq;
using Eldren.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Animações do Arcanista. O Warrior Pack Bundle 3 FREE não tem mago: o lanceiro (estocada, passo) e o martelo
/// (golpe do alto, guarda) são os que seguram uma haste, e com o cajado leem como magia.
public static class MageAnimations
{
    const string Pack = "Assets/ExplosiveLLC/Warrior Pack Bundle 3 FREE/";
    const string Folder = "Assets/_Game/Art/Characters";

    [MenuItem("Tools/MMORPG/Animações do Arcanista")]
    public static void Build()
    {
        string path = Folder + "/Mage.controller";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CopyAsset(Folder + "/Hero.controller", path); // pulo, queda e esquiva continuam os do herói
        var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        var sm = ctl.layers[0].stateMachine;
        AnimatorState State(string name) => sm.states.First(s => s.state.name == name).state;

        var idle = State("Idle");
        var walk = State("Walk");
        idle.motion = Clip("Spearman", "Idle");
        var stride = new BlendTree { name = "Passo", blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(stride, ctl);
        stride.children = new[]
        {
            new ChildMotion { motion = Clip("Spearman", "Walk"), threshold = 3.5f, timeScale = 1 },
            // correndo, "Rate" chega a 2,2; a corrida do pacote já anda a 6,4 m/s
            new ChildMotion { motion = Clip("Spearman", "Run"), threshold = 7, timeScale = 0.5f },
        };
        walk.motion = stride;

        var attack = State("Attack");
        attack.motion = Clip("Spearman", "Attack1", 0.45f); // sai a cada clique: sem ajoelhar toda vez
        attack.speed = 1.9f; // solta em 0,50 s do clipe = PlayerCombat.castDelay
        attack.transitions[0].exitTime = 0.8f;
        LeaveWalking(attack, walk, 0.5f);

        var heavy = sm.AddState("Heavy");
        heavy.motion = Clip("Hammer", "Attack1", 0.7f);
        heavy.speed = 1.5f; // bate em 0,66 s do clipe = PlayerCombat.heavyDelay
        Back(heavy, idle, 0.8f);
        LeaveWalking(heavy, walk, 0.45f);

        var guard = sm.AddState("Guard");
        guard.motion = Clip("Hammer", "Idle");
        Back(guard, idle, 0.8f); // 1,6 s, o tempo do escudo
        LeaveWalking(guard, walk, 0.05f);

        EditorUtility.SetDirty(ctl);
        AssetDatabase.SaveAssets();

        var weapon = Object.FindAnyObjectByType<ClassWeapon>(FindObjectsInactive.Include);
        if (!weapon) { Debug.LogWarning("[Eldren] Abra a cena do jogo e rode de novo: ClassWeapon não encontrado."); return; }
        weapon.mageAnimations = ctl;
        EditorUtility.SetDirty(weapon);
        EditorSceneManager.MarkSceneDirty(weapon.gameObject.scene);
    }

    static void Back(AnimatorState from, AnimatorState idle, float exit)
    {
        var t = from.AddTransition(idle);
        t.hasExitTime = true;
        t.exitTime = exit;
        t.duration = 0.2f;
    }

    /// Andando, as pernas voltam a andar logo que a magia sai, em vez de deslizar até o fim da pose.
    static void LeaveWalking(AnimatorState from, AnimatorState walk, float exit)
    {
        var t = from.AddTransition(walk);
        t.hasExitTime = true;
        t.exitTime = exit;
        t.duration = 0.15f;
        t.AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
    }

    /// "body" reduz o movimento de pernas, tronco e raiz em relação à pose inicial; os braços ficam inteiros.
    /// Cópia sem os eventos do pacote (Hit, FootL…): ninguém os recebe aqui, e cada um viraria erro no console.
    static AnimationClip Clip(string warrior, string name, float body = 1)
    {
        string source = $"{Pack}{warrior} Warrior Mecanim Animation Pack/Animations/{warrior}@{name}.FBX";
        var clip = Object.Instantiate(AssetDatabase.LoadAllAssetsAtPath(source).OfType<AnimationClip>().First(c => !c.name.StartsWith("__")));
        AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
        if (body < 1)
            foreach (var b in AnimationUtility.GetCurveBindings(clip).Where(b => !b.propertyName.Contains("Arm") && !b.propertyName.Contains("arm") && !b.propertyName.Contains("Hand") && !b.propertyName.Contains("Shoulder")))
            {
                var curve = AnimationUtility.GetEditorCurve(clip, b);
                float rest = curve.Evaluate(0);
                AnimationUtility.SetEditorCurve(clip, b, new AnimationCurve(curve.keys.Select(k => new Keyframe(k.time, Mathf.Lerp(rest, k.value, body), k.inTangent * body, k.outTangent * body)).ToArray()));
            }
        string path = $"{Folder}/Mage_{warrior}_{name}.anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
