using UnityEngine;
using UnityEngine.Tilemaps;

// Visual tiles only. Gameplay collision and turret tiles stay on their original maps.
public sealed class DungeonSurfaceView : MonoBehaviour
{
    public Tilemap floor, walls, ornaments;
    public TileBase[] floorTiles, wallTiles, towerTiles;
    [Min(1)] public int towerSpacing = 3;
    public void PaintRow(int left, int y, int width)
    {
        if (floor && floorTiles != null && floorTiles.Length > 0)
            // Extend beneath the two existing collision-wall cells as well.
            // Wall art renders above this floor; walkable bounds remain unchanged.
            for (int x = left - 1; x <= left + width; x++)
                floor.SetTile(new Vector3Int(x,y,0), floorTiles[Variant(x,y,floorTiles.Length)]);
        PaintWall(left-1,y); PaintWall(left+width,y);
    }
    void PaintWall(int x,int y)
    {
        if (walls && wallTiles != null && wallTiles.Length > 0)
            walls.SetTile(new Vector3Int(x,y,0),wallTiles[Variant(x,y,wallTiles.Length)]);
        if (ornaments && towerTiles != null && towerTiles.Length > 0 && y % Mathf.Max(1,towerSpacing)==0)
            ornaments.SetTile(new Vector3Int(x,y,0),towerTiles[Variant(x,y,towerTiles.Length)]);
    }
    static int Variant(int x,int y,int count)
    {
        unchecked { return (int)((uint)(x*73856093 ^ y*19349663) % (uint)count); }
    }
}
