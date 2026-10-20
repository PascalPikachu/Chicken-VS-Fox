using UnityEngine;

// Persistent scene handles. Root position/scale are the authored world-space layout.
[ExecuteAlways]
public class BattleSceneLayout : MonoBehaviour
{
    public MobileBounceGame game;
    [Header("素材与界面入口：点击引用定位后编辑")]
    public MobileBounceVisualLibrary artworkLibrary;
    public MobileBounceCanvasUI canvasUI;
    public SpriteRenderer darkGridArtwork;
    public SpriteRenderer lightGridArtwork;
    [Header("场景布局：可在 Scene 中移动、缩放")]
    public Transform background;
    public Transform grid;
    public Transform leftFence;
    public Transform rightFence;
    public Transform topFence;
    [Tooltip("在此节点下添加 Sprite Renderer 装饰，可直接调整位置、旋转、尺寸。装饰预先显示在开始界面后方，随开始界面渐隐自然露出。")]
    public Transform decorations;

    private void OnEnable() { Refresh(); }
    private void Update()
    {
        if (!Application.isPlaying) Refresh();
    }

    // Both the editor preview and runtime use the sprite rectangle, without automatic rotation.
    public static void FitGridSprite(SpriteRenderer renderer)
    {
        if (renderer == null || renderer.sprite == null) return;
        Bounds bounds = renderer.sprite.bounds;
        renderer.drawMode = SpriteDrawMode.Simple;
        Transform art = renderer.transform;
        art.localRotation = Quaternion.identity;
        art.localScale = new Vector3(1f / Mathf.Max(.001f, bounds.size.x), 1f / Mathf.Max(.001f, bounds.size.y), 1f);
        Vector3 center = bounds.center;
        if (renderer.flipX) center.x = -center.x;
        if (renderer.flipY) center.y = -center.y;
        art.localPosition = -Vector3.Scale(center, art.localScale);
    }

    private Transform Ensure(ref Transform handle, string name, Vector3 position, Vector2 size)
    {
        if (handle != null) return handle;
        Transform existing = transform.Find(name);
        if (existing != null) { handle = existing; return handle; }
        GameObject item = new GameObject(name);
        handle = item.transform;
        handle.SetParent(transform, false);
        handle.position = position;
        handle.localScale = new Vector3(size.x, size.y, 1f);
        return handle;
    }

    private void Preview(Transform handle, Sprite sprite, Color color, int order, bool horizontal, bool flipX = false)
    {
        if (handle == null || sprite == null) return;
        Transform art = handle.Find("Preview Artwork");
        if (art == null)
        {
            art = new GameObject("Preview Artwork").transform;
            art.SetParent(handle, false);
        }
        SpriteRenderer renderer = art.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = art.gameObject.AddComponent<SpriteRenderer>();
        renderer.enabled = !Application.isPlaying;
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.flipX = flipX;
        renderer.sortingOrder = order;
        Bounds bounds = game.GetFenceVisibleBounds(sprite);
        bool rotate = horizontal != (bounds.size.x >= bounds.size.y);
        Quaternion rotation = Quaternion.Euler(0, 0, rotate ? 90 : 0);
        art.localRotation = rotation;
        art.localScale = new Vector3(1f / Mathf.Max(.001f, bounds.size.x), 1f / Mathf.Max(.001f, bounds.size.y), 1f);
        // Compensate the parent handle's nonuniform scale before a quarter turn.
        if (rotate)
            art.localScale = new Vector3(handle.localScale.y / Mathf.Max(.001f, handle.localScale.x * bounds.size.x),
                handle.localScale.x / Mathf.Max(.001f, handle.localScale.y * bounds.size.y), 1f);
        Vector3 center = bounds.center;
        if (flipX) center.x = -center.x;
        art.localPosition = -(rotation * Vector3.Scale(center, art.localScale));
    }

    [ContextMenu("刷新战斗场景预览")]
    public void Refresh()
    {
        if (game == null) return;
        if (Application.isPlaying)
        {
            // Decorations are part of the prebuilt world, already present beneath
            // the menu throughout its fade. Individual authored child states remain intact.
            if (decorations != null) decorations.gameObject.SetActive(true);
            foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>(true))
                if (decorations == null || !renderer.transform.IsChildOf(decorations)) renderer.enabled = false;
            return;
        }
        Rect board = game.GetBattleBoardRect();
        Ensure(ref decorations, "Battle Decorations", Vector3.zero, Vector2.one);
        decorations.gameObject.SetActive(true);
        Ensure(ref background, "Battle Background", game.gameBackgroundPosition, game.gameBackgroundSize);
        Ensure(ref grid, "Battle Grid", board.center, board.size);
        Ensure(ref leftFence, "Left Fence", new Vector3(board.xMin, board.center.y), new Vector2(.63f, board.height));
        Ensure(ref rightFence, "Right Fence", new Vector3(board.xMax, board.center.y), new Vector2(.63f, board.height));
        Ensure(ref topFence, "Top Fence", new Vector3(board.center.x, board.yMax), new Vector2(board.width, 1.06f));
        MobileBounceVisualLibrary library = game.visualLibrary != null ? game.visualLibrary : FindFirstObjectByType<MobileBounceVisualLibrary>();
        if (library == null) return;
        artworkLibrary = library;
        canvasUI = FindFirstObjectByType<MobileBounceCanvasUI>();
        Transform darkSource = library.transform.Find("Dark Grid Cell");
        Transform lightSource = library.transform.Find("Light Grid Cell");
        darkGridArtwork = darkSource != null ? darkSource.GetComponent<SpriteRenderer>() : null;
        lightGridArtwork = lightSource != null ? lightSource.GetComponent<SpriteRenderer>() : null;
        if (topFence != null) topFence.gameObject.SetActive(false);
        if (leftFence != null) leftFence.gameObject.SetActive(false);
        if (rightFence != null) rightFence.gameObject.SetActive(false);
        foreach (Transform handle in new[] { background })
        {
            string key = handle == background ? "Game Background" : handle.name;
            Transform source = library.transform.Find(key);
            SpriteRenderer renderer = source != null ? source.GetComponent<SpriteRenderer>() : null;
            Sprite sprite = renderer != null ? renderer.sprite : null;
            Color color = renderer != null ? renderer.color : Color.white;
            if (handle == background && game.gameBackgroundSprite != null) { sprite = game.gameBackgroundSprite; color = game.gameBackgroundColor; }
            MobileBounceGame.FenceSettings fence = handle == leftFence ? game.leftFence : handle == rightFence ? game.rightFence : handle == topFence ? game.topFence : null;
            if (fence != null && fence.sprite != null) { sprite = fence.sprite; color = fence.color; }
            Preview(handle, sprite, color, handle == background ? game.gameBackgroundSortingOrder : 95, handle == background ? (sprite != null && sprite.bounds.size.x >= sprite.bounds.size.y) : handle == topFence,
                fence != null && fence.flipX);
        }
        for (int row = 0; row < game.gridRows; row++)
        for (int col = 0; col < game.gridColumns; col++)
        {
            string name = "Cell " + row + " " + col;
            Transform cell = grid.Find(name);
            if (cell == null) { cell = new GameObject(name).transform; cell.SetParent(grid, false); }
            cell.localPosition = new Vector3((col + .5f) / game.gridColumns - .5f, (row + .5f) / game.gridRows - .5f, 0);
            cell.localScale = new Vector3(1f / game.gridColumns, 1f / game.gridRows, 1);
            Transform source = library.transform.Find((row + col) % 2 == 0 ? "Dark Grid Cell" : "Light Grid Cell");
            SpriteRenderer sr = source != null ? source.GetComponent<SpriteRenderer>() : null;
            if (sr != null && sr.sprite != null)
            {
                Transform art = cell.Find("Preview Artwork");
                if (art == null) { art = new GameObject("Preview Artwork").transform; art.SetParent(cell, false); }
                SpriteRenderer preview = art.GetComponent<SpriteRenderer>();
                if (preview == null) preview = art.gameObject.AddComponent<SpriteRenderer>();
                preview.enabled = true;
                preview.sprite = sr.sprite;
                preview.color = sr.color;
                preview.sharedMaterial = sr.sharedMaterial;
                preview.flipX = sr.flipX;
                preview.flipY = sr.flipY;
                preview.sortingOrder = -10;
                FitGridSprite(preview);
            }
        }
        // Remove stale generated cells when the board dimensions change.
        foreach (Transform cell in grid)
        {
            if (!cell.name.StartsWith("Cell ")) continue;
            string[] parts = cell.name.Split(' ');
            if (parts.Length == 3 && int.TryParse(parts[1], out int row) && int.TryParse(parts[2], out int col))
                cell.gameObject.SetActive(row < game.gridRows && col < game.gridColumns);
        }
    }

    [ContextMenu("将地砖布局对齐逻辑棋盘")]
    public void AlignGridToBoard()
    {
        if (Application.isPlaying || game == null || grid == null) return;
        Rect board = game.GetBattleBoardRect();
        grid.position = board.center;
        grid.rotation = Quaternion.identity;
        Vector3 parentScale = grid.parent != null ? grid.parent.lossyScale : Vector3.one;
        grid.localScale = new Vector3(board.width / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
            board.height / Mathf.Max(.001f, Mathf.Abs(parentScale.y)), 1f);
        Refresh();
    }
}
