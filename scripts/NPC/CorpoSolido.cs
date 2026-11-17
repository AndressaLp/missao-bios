using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace MissaoBios.scripts.NPC
{
    public static class CorpoSolido
    {
        public static void Garantir(Node2D npc)
        {
            foreach (Node filho in npc.GetChildren())
            {
                if (filho is StaticBody2D existente &&
                    existente.GetChildren(). OfType<CollisionShape2D>().Any(c => c.Shape != null && !c.Disabled))
                    return;
            }

            var tamanho = new Vector2(12f, 8f);
            var centro = Vector2.Zero;

            var sprite = npc.GetNodeOrNull<Sprite2D>("Sprite2D");
            if (sprite?.Texture != null)
            {
                Vector2 bruto = sprite.RegionEnabled
                    ? sprite.RegionRect.Size
                    : sprite.Texture.GetSize() / new Vector2(sprite.Hframes, sprite.Vframes);
                Vector2 s = bruto * sprite.Scale;

                tamanho = new Vector2(Mathf.Max(8f, s.X * 0.6f), Mathf.Max(6f, s.Y * 0.3f));

                float baixo = sprite.Centered ? sprite.Position.Y + s.Y / 2f : sprite.Position.Y + s.Y;
                float meioX = sprite.Centered ? sprite.Position.X : sprite.Position.X + s.X / 2f;
                centro = new Vector2(meioX, baixo - tamanho.Y / 2f);
            }

            var corpo = new StaticBody2D { Name = "CorpoAuto" };
            corpo.AddChild(new CollisionShape2D
            {
                Shape = new RectangleShape2D { Size = tamanho },
                Position = centro,
            });
            npc.AddChild(corpo);
        }
    }
}