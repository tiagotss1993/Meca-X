using System.Collections;
using UnityEngine;

/// <summary>Porte de ShatterSprite.gd: usa o recorte (16,16,16,48) px da textura, girado 15°.</summary>
public class X8ShatterSprite : MonoBehaviour
{
    public Texture2D texture;
    public Rect regionPx = new Rect(16, 16, 16, 48);     // coordenadas do Godot (origem no topo)
    public float pixelsPerUnit = 16f;

    void Start()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (texture)
        {
            var r = new Rect(regionPx.x, texture.height - regionPx.y - regionPx.height, regionPx.width, regionPx.height);
            sr.sprite = Sprite.Create(texture, r, new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }
        transform.rotation = Quaternion.Euler(0f, 0f, -15f);
    }
}
