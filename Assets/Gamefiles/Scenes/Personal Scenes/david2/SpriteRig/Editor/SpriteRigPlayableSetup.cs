// Made by SpriteRig (https://spriterig.com).
//
// Builds the playable scene the first time this project is opened: it cuts the
// sprite sheet into sprites, makes an animation clip for each animation and an
// Animator Controller that plays them, and lays out a small level with the
// character in it. What it makes goes in Assets/SpriteRig/Generated and
// Assets/SpriteRig/Playable.unity.
//
// To build it again from scratch: Tools > SpriteRig > Rebuild Playable Scene.
// Once the scene is yours, you can delete this file.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class SpriteRigPlayableSetup
{
    const string Folder = "Assets/SpriteRig";
    const string Generated = Folder + "/Generated";
    const string ScenePath = Folder + "/Playable.unity";
    const float PixelsPerUnit = 100f;

    // What playable.json holds. The fields are filled in by JsonUtility, which
    // the compiler cannot see: hence no warning that nothing assigns them.
#pragma warning disable 0649
    [Serializable]
    class Data
    {
        public string character;
        public string title;
        public string kind;
        public int cell;
        public int fps;
        public bool pixelArt;
        public float pivotY;
        public int drawnFacing;
        public string mirroredSide;
        public float speed;
        public float viewSize;
        public float viewHeight;
        public float bodyWidth;
        public float bodyHeight;
        public float feetRadius;
        public float floorWidth;
        public float wallWidth;
        public float wallHeight;
        public float fieldWidth;
        public float fieldHeight;
        public float fieldWall;
        public Point[] rocks;
        public Sheet[] sheets;
    }

    [Serializable]
    class Point
    {
        public float x;
        public float y;
    }

    [Serializable]
    class Sheet
    {
        public string file;
        public Anim[] animations;
    }

    [Serializable]
    class Anim
    {
        public string name;
        public bool loop;
        public Cell[] frames;
    }

    [Serializable]
    class Cell
    {
        public int x;
        public int y;
    }
#pragma warning restore 0649

    static SpriteRigPlayableSetup()
    {
        // Without a window (batch mode) nothing is built by itself: call Build.
        if (!Application.isBatchMode) EditorApplication.delayCall += BuildIfNew;
    }

    static void BuildIfNew()
    {
        // Only for a project that has never been built: once the scene or the
        // Generated folder is there, they are yours, and moving or renaming the
        // scene must not make this build over them.
        if (File.Exists(ScenePath) || AssetDatabase.IsValidFolder(Generated)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Build();
    }

    [MenuItem("Tools/SpriteRig/Rebuild Playable Scene")]
    static void Rebuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("SpriteRig: stop the game before rebuilding the playable scene.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    public static void Build()
    {
        AssetDatabase.Refresh();
        Data data = JsonUtility.FromJson<Data>(File.ReadAllText(Folder + "/playable.json"));

        if (AssetDatabase.IsValidFolder(Generated)) AssetDatabase.DeleteAsset(Generated);
        AssetDatabase.CreateFolder(Folder, "Generated");
        AssetDatabase.CreateFolder(Generated, "Sprites");

        // The sprites and a clip for each animation.
        var clips = new List<AnimationClip>();
        Sprite firstSprite = null;
        foreach (Sheet sheet in data.sheets)
        {
            Texture2D texture = ImportPicture(Folder + "/" + sheet.file, data.pixelArt, PixelsPerUnit);
            foreach (Anim anim in sheet.animations)
            {
                var sprites = new Sprite[anim.frames.Length];
                for (int i = 0; i < sprites.Length; i++)
                {
                    Cell cell = anim.frames[i];
                    // The sheet's frames are counted from its top; Unity counts from the bottom.
                    var rect = new Rect(cell.x, texture.height - cell.y - data.cell, data.cell, data.cell);
                    sprites[i] = SaveSprite(texture, rect, new Vector2(0.5f, data.pivotY), PixelsPerUnit, anim.name + "_" + i.ToString("00"));
                }
                if (firstSprite == null) firstSprite = sprites[0];
                clips.Add(SaveClip(anim.name, anim.loop, data.fps, sprites));
            }
        }

        // The controller: one state per clip, played by name from PlayerController.
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(Generated + "/" + data.character + ".controller");
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        for (int i = 0; i < clips.Count; i++)
        {
            AnimatorState state = machine.AddState(clips[i].name);
            state.motion = clips[i];
            if (i == 0) machine.defaultState = state;
        }

        // The plain white square the level is made of, with its middle and with
        // its bottom edge as the point it is placed by.
        Texture2D white = ImportPicture(Folder + "/Square.png", true, 4f);
        var whole = new Rect(0f, 0f, white.width, white.height);
        Sprite square = SaveSprite(white, whole, new Vector2(0.5f, 0.5f), 4f, "Square");
        Sprite squareBase = SaveSprite(white, whole, new Vector2(0.5f, 0f), 4f, "SquareBase");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        bool topDown = data.kind == "topdown";

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, data.viewHeight, -10f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = data.viewSize;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = topDown ? new Color(0.13f, 0.17f, 0.14f) : new Color(0.56f, 0.71f, 0.84f);
        cameraObject.AddComponent<AudioListener>();

        var player = new GameObject("Player");
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        // No friction: rubbing along the floor or a wall would hold the character
        // under its walking speed.
        var smooth = new PhysicsMaterial2D();
        smooth.name = "Smooth";
        smooth.friction = 0f;
        smooth.bounciness = 0f;
        AssetDatabase.CreateAsset(smooth, Generated + "/Smooth.physicsMaterial2D");
        body.sharedMaterial = smooth;

        var look = new GameObject("Sprite");
        look.transform.SetParent(player.transform, false);
        SpriteRenderer picture = look.AddComponent<SpriteRenderer>();
        picture.sprite = firstSprite;
        picture.spriteSortPoint = SpriteSortPoint.Pivot;
        Animator animator = look.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        if (topDown)
        {
            float w = data.fieldWidth;
            float h = data.fieldHeight;
            float t = data.fieldWall;
            Box("Ground", square, new Color(0.42f, 0.62f, 0.38f), new Vector2(0f, 0f), new Vector2(w, h), -2, false);
            var wallColour = new Color(0.2f, 0.26f, 0.21f);
            Box("WallTop", square, wallColour, new Vector2(0f, h / 2f + t / 2f), new Vector2(w + t * 2f, t), -1, true);
            Box("WallBottom", square, wallColour, new Vector2(0f, -h / 2f - t / 2f), new Vector2(w + t * 2f, t), -1, true);
            Box("WallLeft", square, wallColour, new Vector2(-w / 2f - t / 2f, 0f), new Vector2(t, h), -1, true);
            Box("WallRight", square, wallColour, new Vector2(w / 2f + t / 2f, 0f), new Vector2(t, h), -1, true);
            for (int i = 0; i < data.rocks.Length; i++)
            {
                // A rock stands at the middle of its base: that is where it meets
                // the ground, which is what decides whether it is drawn in front
                // of the character or behind.
                var rock = new GameObject("Rock" + (i + 1));
                rock.transform.position = new Vector3(data.rocks[i].x, data.rocks[i].y, 0f);
                BoxCollider2D rockShape = rock.AddComponent<BoxCollider2D>();
                rockShape.size = new Vector2(0.96f, 0.44f);
                rockShape.offset = new Vector2(0f, 0.22f);
                GameObject rockLook = Box("Look", squareBase, new Color(0.5f, 0.52f, 0.56f), Vector2.zero, new Vector2(0.96f, 0.84f), 0, false);
                rockLook.transform.SetParent(rock.transform, false);
            }

            player.transform.position = new Vector3(0f, -1.2f, 0f);
            // Seen from above there is no falling.
            body.gravityScale = 0f;
            CircleCollider2D feet = player.AddComponent<CircleCollider2D>();
            feet.radius = data.feetRadius;
            feet.offset = new Vector2(0f, data.feetRadius);
        }
        else
        {
            float floor = data.floorWidth;
            var ground = new Color(0.25f, 0.3f, 0.27f);
            // Drawn well past the walls, so beyond them there is only more ground.
            Box("Floor", square, ground, new Vector2(0f, -10f), new Vector2(floor + 80f, 20f), -1, true);
            float wallX = floor / 2f + data.wallWidth / 2f;
            Box("WallLeft", square, ground, new Vector2(-wallX, data.wallHeight / 2f), new Vector2(data.wallWidth, data.wallHeight), -1, true);
            Box("WallRight", square, ground, new Vector2(wallX, data.wallHeight / 2f), new Vector2(data.wallWidth, data.wallHeight), -1, true);

            player.transform.position = Vector3.zero;
            body.gravityScale = 3f;
            CapsuleCollider2D shape = player.AddComponent<CapsuleCollider2D>();
            shape.direction = CapsuleDirection2D.Vertical;
            shape.size = new Vector2(data.bodyWidth, data.bodyHeight);
            shape.offset = new Vector2(0f, data.bodyHeight / 2f);
        }

        PlayerController controls = player.AddComponent<PlayerController>();
        controls.speed = data.speed;
        controls.sprite = picture;
        controls.animator = animator;
        controls.view = cameraObject.transform;
        controls.viewHeight = data.viewHeight;
        ApplyFacing(controls, data);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("SpriteRig: the playable scene is ready (" + ScenePath + "). Press Play.");
    }

    static void ApplyFacing(PlayerController controls, Data data)
    {
        controls.drawnFacing = data.drawnFacing;
    }

    // Sets a picture up as a sprite texture and returns it.
    static Texture2D ImportPicture(string path, bool sharp, float pixelsPerUnit)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new FileNotFoundException("SpriteRig: " + path + " is missing or is not a picture.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        // Pixel art stays crisp; painted art is smoothed.
        importer.filterMode = sharp ? FilterMode.Point : FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        // A sheet is wider than Unity's usual limit of 2048 pixels.
        importer.maxTextureSize = 16384;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Sprite SaveSprite(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, string name)
    {
        Sprite sprite = Sprite.Create(texture, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        sprite.name = name;
        AssetDatabase.CreateAsset(sprite, Generated + "/Sprites/" + name + ".asset");
        return sprite;
    }

    static AnimationClip SaveClip(string name, bool loop, int fps, Sprite[] sprites)
    {
        var clip = new AnimationClip();
        clip.name = name;
        clip.frameRate = fps;
        // One key per frame, and the last frame once more at the end so that it
        // is shown for as long as the others.
        var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i < keys.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe();
            keys[i].time = i / (float)fps;
            keys[i].value = sprites[Mathf.Min(i, sprites.Length - 1)];
        }
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, Generated + "/" + name + ".anim");
        return clip;
    }

    // A stretched, tinted square. A solid one stops the character.
    static GameObject Box(string name, Sprite sprite, Color colour, Vector2 position, Vector2 size, int order, bool solid)
    {
        var box = new GameObject(name);
        box.transform.position = new Vector3(position.x, position.y, 0f);
        box.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer look = box.AddComponent<SpriteRenderer>();
        look.sprite = sprite;
        look.color = colour;
        look.sortingOrder = order;
        look.spriteSortPoint = SpriteSortPoint.Pivot;
        if (solid)
        {
            BoxCollider2D shape = box.AddComponent<BoxCollider2D>();
            shape.size = Vector2.one;
            shape.offset = Vector2.zero;
        }
        return box;
    }
}
