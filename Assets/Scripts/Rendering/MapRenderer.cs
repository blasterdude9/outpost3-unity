using UnityEngine;

namespace Outpost3
{
    public class MapRenderer : MonoBehaviour
    {
        GameObject _root;

        public void Build(GameMap map)
        {
            if (_root) Destroy(_root);
            _root = new GameObject("Terrain");
            _root.transform.SetParent(transform);

            float ts = GameManager.TileSize;

            // Build one big mesh for the entire terrain instead of per-tile quads
            // This avoids any shader/material issues completely
            int w = map.Width, h = map.Height;

            // Create mesh
            var mesh = new Mesh();
            mesh.name = "TerrainMesh";

            var verts   = new Vector3[w * h * 4];
            var colors  = new Color[w * h * 4];
            var uvs     = new Vector2[w * h * 4];
            var tris    = new int[w * h * 6];
            int vi = 0, ti = 0;

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = TileColor(map.GetTile(x, y));
                float x0 = x * ts, x1 = x0 + ts;
                float z0 = y * ts, z1 = z0 + ts;

                verts[vi]   = new Vector3(x0, 0, z0);
                verts[vi+1] = new Vector3(x1, 0, z0);
                verts[vi+2] = new Vector3(x1, 0, z1);
                verts[vi+3] = new Vector3(x0, 0, z1);

                colors[vi] = colors[vi+1] = colors[vi+2] = colors[vi+3] = c;
                uvs[vi]   = new Vector2(0,0);
                uvs[vi+1] = new Vector2(1,0);
                uvs[vi+2] = new Vector2(1,1);
                uvs[vi+3] = new Vector2(0,1);

                tris[ti]   = vi;   tris[ti+1] = vi+3; tris[ti+2] = vi+2;
                tris[ti+3] = vi;   tris[ti+4] = vi+2; tris[ti+5] = vi+1;

                vi += 4; ti += 6;
            }

            mesh.vertices  = verts;
            mesh.colors    = colors;
            mesh.uv        = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            // Create GameObject with mesh
            var go = new GameObject("TerrainMesh");
            go.transform.SetParent(_root.transform);
            go.transform.localPosition = Vector3.zero;

            var mf = go.AddComponent<MeshFilter>();
            mf.mesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            // Use vertex colors shader
            Shader sh = Shader.Find("Unlit/Color");
            // Try to use a vertex color shader
            var mat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard"));
            mat.color = Color.white;
            // For vertex colors in URP we need the particle shader or similar
            // Use Standard with vertex color support
            mr.material = mat;

            // Since vertex colors may not work easily, let's use a simpler approach:
            // One sub-mesh per color group would be complex, so use a texture instead
            // Build a texture where each pixel = one tile
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.filterMode = FilterMode.Point;
            for (int y2 = 0; y2 < h; y2++)
            for (int x2 = 0; x2 < w;  x2++)
                tex.SetPixel(x2, y2, TileColor(map.GetTile(x2, y2)));
            tex.Apply();

            // Use unlit textured shader - works in ALL Unity versions
            var matTex = new Material(Shader.Find("Unlit/Texture"));
            if (matTex.shader.name.Contains("Error") || matTex.shader == null)
                matTex = new Material(Shader.Find("Standard"));
            matTex.mainTexture = tex;
            mr.material = matTex;

            // Terrain collider
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
        }

        static Color TileColor(TileType t) => t switch {
            TileType.Lava       => new Color(0.95f, 0.35f, 0.02f),
            TileType.Blight     => new Color(0.30f, 0.06f, 0.35f),
            TileType.CommonOre  => new Color(0.60f, 0.50f, 0.08f),
            TileType.RareOre    => new Color(0.15f, 0.55f, 0.80f),
            TileType.Rock       => new Color(0.30f, 0.28f, 0.26f),
            TileType.Impassable => new Color(0.10f, 0.08f, 0.06f),
            _                   => new Color(0.18f, 0.14f, 0.10f)
        };
    }
}
