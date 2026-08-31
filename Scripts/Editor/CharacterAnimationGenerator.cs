using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using System.Collections.Generic;
using System.IO;

public class CharacterAnimationGenerator
{
    [MenuItem("Tools/Animation/Generate Character Animations")]
    public static void Generate()
    {
        // 1. Load sprites
        string spriteSheetPath = "Assets/Resources/Students/Himmel.png";
        Object[] objects = AssetDatabase.LoadAllAssetsAtPath(spriteSheetPath);
        List<Sprite> sprites = new List<Sprite>();
        foreach (var obj in objects)
        {
            if (obj is Sprite sprite)
            {
                sprites.Add(sprite);
            }
        }

        if (sprites.Count == 0)
        {
            Debug.LogError($"[CharacterAnimationGenerator] No sprites found at {spriteSheetPath}. Ensure the texture is imported as Multiple sprites.");
            return;
        }

        // Sort sprites numerically by name (e.g. Sprite_0, Sprite_1, Sprite_10)
        sprites.Sort((a, b) => {
            string[] partsA = a.name.Split('_');
            string[] partsB = b.name.Split('_');
            if (partsA.Length > 1 && partsB.Length > 1 &&
                int.TryParse(partsA[1], out int numA) && int.TryParse(partsB[1], out int numB))
            {
                return numA.CompareTo(numB);
            }
            return string.Compare(a.name, b.name, System.StringComparison.Ordinal);
        });

        string dir = "Assets/Resources/Students/Animations";
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        // Helper to create and save a clip
        AnimationClip CreateClip(string clipName, List<Sprite> clipSprites, float frameRate = 8f, bool loop = true)
        {
            AnimationClip clip = new AnimationClip();
            clip.frameRate = frameRate;
            
            if (loop)
            {
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
            }

            EditorCurveBinding binding = new EditorCurveBinding();
            binding.type = typeof(SpriteRenderer);
            binding.path = "";
            binding.propertyName = "m_Sprite";

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[clipSprites.Count + (loop ? 1 : 0)];
            for (int i = 0; i < clipSprites.Count; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe();
                keyframes[i].time = i / frameRate;
                keyframes[i].value = clipSprites[i];
            }
            if (loop)
            {
                keyframes[clipSprites.Count] = new ObjectReferenceKeyframe();
                keyframes[clipSprites.Count].time = clipSprites.Count / frameRate;
                keyframes[clipSprites.Count].value = clipSprites[0];
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            
            string assetPath = $"{dir}/{clipName}.anim";
            AssetDatabase.CreateAsset(clip, assetPath);
            return clip;
        }

        // 3. Create all 36 clips (9 Actions * 4 Directions)
        
        // 1. Idle (0 ~ 15) - 4 frames each
        var idleDown = CreateClip("Character_Idle_Down", sprites.GetRange(0, 4), 6f, true);
        var idleUp = CreateClip("Character_Idle_Up", sprites.GetRange(4, 4), 6f, true);
        var idleLeft = CreateClip("Character_Idle_Left", sprites.GetRange(8, 4), 6f, true);
        var idleRight = CreateClip("Character_Idle_Right", sprites.GetRange(12, 4), 6f, true);

        // 2. Walk (16 ~ 39) - 6 frames each
        var walkDown = CreateClip("Character_Walk_Down", sprites.GetRange(16, 6), 10f, true);
        var walkUp = CreateClip("Character_Walk_Up", sprites.GetRange(22, 6), 10f, true);
        var walkLeft = CreateClip("Character_Walk_Left", sprites.GetRange(28, 6), 10f, true);
        var walkRight = CreateClip("Character_Walk_Right", sprites.GetRange(34, 6), 10f, true);

        // 3. Run (40 ~ 63) - 6 frames each
        var runDown = CreateClip("Character_Run_Down", sprites.GetRange(40, 6), 12f, true);
        var runUp = CreateClip("Character_Run_Up", sprites.GetRange(46, 6), 12f, true);
        var runLeft = CreateClip("Character_Run_Left", sprites.GetRange(52, 6), 12f, true);
        var runRight = CreateClip("Character_Run_Right", sprites.GetRange(58, 6), 12f, true);

        // 4. Pickup (64 ~ 79) - 4 frames each
        var pickupDown = CreateClip("Character_Pickup_Down", sprites.GetRange(64, 4), 8f, false);
        var pickupUp = CreateClip("Character_Pickup_Up", sprites.GetRange(68, 4), 8f, false);
        var pickupLeft = CreateClip("Character_Pickup_Left", sprites.GetRange(72, 4), 8f, false);
        var pickupRight = CreateClip("Character_Pickup_Right", sprites.GetRange(76, 4), 8f, false);

        // 5. Strike (80 ~ 95) - 4 frames each
        var strikeDown = CreateClip("Character_Strike_Down", sprites.GetRange(80, 4), 8f, false);
        var strikeUp = CreateClip("Character_Strike_Up", sprites.GetRange(84, 4), 8f, false);
        var strikeLeft = CreateClip("Character_Strike_Left", sprites.GetRange(88, 4), 8f, false);
        var strikeRight = CreateClip("Character_Strike_Right", sprites.GetRange(92, 4), 8f, false);

        // 6. Chop (96 ~ 111) - 4 frames each
        var chopDown = CreateClip("Character_Chop_Down", sprites.GetRange(96, 4), 8f, false);
        var chopUp = CreateClip("Character_Chop_Up", sprites.GetRange(100, 4), 8f, false);
        var chopLeft = CreateClip("Character_Chop_Left", sprites.GetRange(104, 4), 8f, false);
        var chopRight = CreateClip("Character_Chop_Right", sprites.GetRange(108, 4), 8f, false);

        // 7. Seed (112 ~ 123) - 3 frames each
        var seedDown = CreateClip("Character_Seed_Down", sprites.GetRange(112, 3), 6f, false);
        var seedUp = CreateClip("Character_Seed_Up", sprites.GetRange(115, 3), 6f, false);
        var seedLeft = CreateClip("Character_Seed_Left", sprites.GetRange(118, 3), 6f, false);
        var seedRight = CreateClip("Character_Seed_Right", sprites.GetRange(121, 3), 6f, false);

        // 8. Water (124 ~ 139) - 4 frames each
        var waterDown = CreateClip("Character_Water_Down", sprites.GetRange(124, 4), 8f, false);
        var waterUp = CreateClip("Character_Water_Up", sprites.GetRange(128, 4), 8f, false);
        var waterLeft = CreateClip("Character_Water_Left", sprites.GetRange(132, 4), 8f, false);
        var waterRight = CreateClip("Character_Water_Right", sprites.GetRange(136, 4), 8f, false);

        // 9. Reap (140 ~ 155) - 4 frames each
        var reapDown = CreateClip("Character_Reap_Down", sprites.GetRange(140, 4), 8f, false);
        var reapUp = CreateClip("Character_Reap_Up", sprites.GetRange(144, 4), 8f, false);
        var reapLeft = CreateClip("Character_Reap_Left", sprites.GetRange(148, 4), 8f, false);
        var reapRight = CreateClip("Character_Reap_Right", sprites.GetRange(152, 4), 8f, false);

        // 4. Create Animator Controller
        string controllerPath = "Assets/Resources/Students/CharacterAnimator.controller";
        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        // Add Parameters
        controller.AddParameter("DirX", AnimatorControllerParameterType.Float);
        controller.AddParameter("DirY", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

        var rootStateMachine = controller.layers[0].stateMachine;

        // Setup States and Blend Trees
        // --- 1. Idle Blend Tree ---
        var idleState = rootStateMachine.AddState("Idle");
        var idleBlendTree = new BlendTree();
        AssetDatabase.CreateAsset(idleBlendTree, $"{dir}/Character_Idle_BlendTree.asset");
        idleBlendTree.blendType = BlendTreeType.SimpleDirectional2D;
        idleBlendTree.blendParameter = "DirX";
        idleBlendTree.blendParameterY = "DirY";
        
        idleBlendTree.AddChild(idleDown, new Vector2(0, -1));
        idleBlendTree.AddChild(idleUp, new Vector2(0, 1));
        idleBlendTree.AddChild(idleLeft, new Vector2(-1, 0));
        idleBlendTree.AddChild(idleRight, new Vector2(1, 0));
        
        idleState.motion = idleBlendTree;

        // --- 2. Walk Blend Tree ---
        var walkState = rootStateMachine.AddState("Walk");
        var walkBlendTree = new BlendTree();
        AssetDatabase.CreateAsset(walkBlendTree, $"{dir}/Character_Walk_BlendTree.asset");
        walkBlendTree.blendType = BlendTreeType.SimpleDirectional2D;
        walkBlendTree.blendParameter = "DirX";
        walkBlendTree.blendParameterY = "DirY";
        
        walkBlendTree.AddChild(walkDown, new Vector2(0, -1));
        walkBlendTree.AddChild(walkUp, new Vector2(0, 1));
        walkBlendTree.AddChild(walkLeft, new Vector2(-1, 0));
        walkBlendTree.AddChild(walkRight, new Vector2(1, 0));
        
        walkState.motion = walkBlendTree;

        // --- Transitions ---
        var idleToWalk = idleState.AddTransition(walkState);
        idleToWalk.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = 0f;

        var walkToIdle = walkState.AddTransition(idleState);
        walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0f;

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CharacterAnimationGenerator] Character Animator Controller and Animations created successfully!");
    }
}
