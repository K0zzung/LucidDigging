using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ConfigureDungeonSurfaces
{
    const string Root="Assets/Datas/DungeonSurfaces";
    [MenuItem("Tools/Lucid Digging/Apply Dungeon Surfaces %#F8")]
    public static void Apply() {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var generator=Object.FindObjectOfType<DungeonGenerator>(true);
        var depth=Object.FindObjectOfType<DepthBackgroundController>(true);
        if(!generator || !depth)throw new System.InvalidOperationException("Open 1655m scene first.");
        var scene=generator.gameObject.scene;
        EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Recovery/DungeonSurfaces");
        if(!File.Exists("Recovery/DungeonSurfaces/Before.unity"))File.Copy(scene.path,"Recovery/DungeonSurfaces/Before.unity");
        Directory.CreateDirectory(Root); AssetDatabase.Refresh();
        var floorPath=Directory.GetFiles("Assets/Images/NewTile","*.png").Single();
        var wallPath=Directory.GetFiles("Assets/Images/Wall","*1.png").Single();
        var towerPath=Directory.GetFiles("Assets/Images/Wall","*2.png").Single();
        var floors=Slice(floorPath,4,1,16);
        var walls=Slice(wallPath,6,5,6);
        var towers=Slice(towerPath,3,1,24);
        var data=new SerializedObject(generator);
        var collision=(Tilemap)data.FindProperty("wallTilemap").objectReferenceValue;
        var surface=generator.GetComponent<DungeonSurfaceView>();
        if(!surface)surface=Undo.AddComponent<DungeonSurfaceView>(generator.gameObject);
        surface.floor=Map(collision,"DungeonFloor",-20);
        surface.walls=Map(collision,"DungeonWallArt",-19);
        surface.ornaments=Map(collision,"DungeonWallTowers",-18);
        surface.floorTiles=Tiles(floors,"Floor",1,1);
        // Lower stone ledges make continuous columns beneath the tall guardian ornaments.
        surface.wallTiles=Tiles(walls.Take(6).ToArray(),"Wall",1,1);
        surface.towerTiles=Tiles(towers,"Tower",1.05f,3f);
        data.FindProperty("surfaceView").objectReferenceValue=surface;data.ApplyModifiedProperties();
        collision.GetComponent<TilemapRenderer>().enabled=false;
        foreach(var renderer in Object.FindObjectsOfType<SpriteRenderer>(true))
            if(renderer.name=="BG" && renderer.sortingOrder>=-20)renderer.sortingOrder=-100;
        var feedback=depth.GetComponent<DungeonWorldFeedback>();
        if(!feedback)feedback=Undo.AddComponent<DungeonWorldFeedback>(depth.gameObject);
        var child=depth.transform.Find("DungeonFeedbackVolume");
        if(!child){var go=new GameObject("DungeonFeedbackVolume");Undo.RegisterCreatedObjectUndo(go,"Dungeon feedback");go.transform.SetParent(depth.transform,false);child=go.transform;}
        var volume=child.GetComponent<Volume>();if(!volume)volume=Undo.AddComponent<Volume>(child.gameObject);
        string profilePath=Root+"/WorldFeedback.asset";
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
        if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,profilePath);
            var colors=profile.Add<ColorAdjustments>();colors.colorFilter.Override(Color.white);
            var vignette=profile.Add<Vignette>();vignette.intensity.Override(0);
            foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
        }
        volume.sharedProfile=profile;volume.isGlobal=true;volume.priority=1100;volume.weight=0;
        feedback.volume=volume;
        var dd=new SerializedObject(depth);dd.FindProperty("worldFeedback").objectReferenceValue=feedback;dd.ApplyModifiedProperties();
        var camera=Camera.main;if(camera){var urp=camera.GetUniversalAdditionalCameraData();urp.renderPostProcessing=true;
            int mask=urp.volumeLayerMask.value;int layer=0;while(layer<31 && (mask & (1<<layer))==0)layer++;child.gameObject.layer=layer;}
        EditorUtility.SetDirty(surface);EditorUtility.SetDirty(feedback);EditorUtility.SetDirty(volume);EditorUtility.SetDirty(profile);
        EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        Debug.Log("[DungeonSurfaces] Applied floor, wall art and URP world feedback to "+scene.path);
    }
    static Tilemap Map(Tilemap source,string name,int order){
        var parent=source.transform.parent;var child=parent.Find(name);
        if(!child){var go=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));Undo.RegisterCreatedObjectUndo(go,"Dungeon tilemap");go.transform.SetParent(parent,false);child=go.transform;}
        child.localPosition=source.transform.localPosition;child.localRotation=source.transform.localRotation;child.localScale=source.transform.localScale;
        var map=child.GetComponent<Tilemap>();map.tileAnchor=source.tileAnchor;
        var renderer=child.GetComponent<TilemapRenderer>();renderer.sortingLayerID=source.GetComponent<TilemapRenderer>().sortingLayerID;renderer.sortingOrder=order;
        return map;
    }
    static Sprite[] Slice(string path,int columns,int rows,int inset){
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out int width,out int height);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;
        int w=width/columns,h=height/rows;
        var slices=new SpriteMetaData[columns*rows];
        for(int row=0;row<rows;row++)for(int col=0;col<columns;col++){
            int i=row*columns+col;slices[i]=new SpriteMetaData{name="Part_"+i.ToString("D2"),rect=new Rect(col*w+inset,height-(row+1)*h+inset,w-2*inset,h-2*inset),pivot=new Vector2(.5f,.5f),alignment=0};
        }
        importer.spritesheet=slices;importer.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
    }
    static TileBase[] Tiles(Sprite[] sprites,string prefix,float width,float height){
        return sprites.Select((sprite,index)=>{
            string path=Root+"/"+prefix+index+".asset";var tile=AssetDatabase.LoadAssetAtPath<Tile>(path);
            if(!tile){tile=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(tile,path);}
            tile.sprite=sprite;tile.colliderType=Tile.ColliderType.None;
            tile.transform=Matrix4x4.Scale(new Vector3(width/sprite.bounds.size.x,height/sprite.bounds.size.y,1));EditorUtility.SetDirty(tile);return (TileBase)tile;
        }).ToArray();
    }
}
