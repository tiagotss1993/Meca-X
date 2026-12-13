using UnityEngine;

/// <summary>Pedaço que voa e cai (restos do inimigo morto). Equivale às partículas "Remains" do Godot.</summary>
public class FlyingPiece : MonoBehaviour
{
    Vector2 velocity;          // unidades/s
    float gravity;             // unidades/s²
    float life, age;
    SpriteRenderer sr;

    public static FlyingPiece Spawn(Sprite sprite, Vector3 position, Vector2 velocityUnits, float gravityUnits, float lifetime, int sortingOrder)
    {
        var go = new GameObject("Remains");
        go.transform.position = position;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = sortingOrder;
        var p = go.AddComponent<FlyingPiece>();
        p.sr = r; p.velocity = velocityUnits; p.gravity = gravityUnits; p.life = lifetime;
        return p;
    }

    void Update()
    {
        age += Time.deltaTime;
        velocity.y -= gravity * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);

        float fadeStart = life * 0.6f;                 // some no final da vida
        if (age > fadeStart)
        {
            var c = sr.color; c.a = Mathf.Clamp01(1f - (age - fadeStart) / (life - fadeStart)); sr.color = c;
        }
        if (age >= life) Destroy(gameObject);
    }
}
