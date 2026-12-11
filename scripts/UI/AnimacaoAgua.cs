using System;
using System.Collections.Generic;
using Godot;
using MissaoBios.scripts.Puzzle.Agua;

namespace MissaoBios.scripts.UI
{
    public partial class AnimacaoAgua : Control
    {
        private class Item
        {
            public ColorRect No;
            public Contaminacao Tipo;
            public Vector2 Base;
            public float Fase;
            public bool Parado;
        }

        private readonly List<Item> _itens = new();
        private readonly List<Node> _extras = new(); // bolhas, vapor, filtro, coletor, itens que sumiram
        private ColorRect _neblina; // o "dissolvido"
        private Tween _tween;
        private bool _animando;
        private double _tempo;
        private readonly Random _rnd = new();

        private Vector2 Tela => Size.X > 1f && Size.Y > 1f ? Size : new Vector2(147f, 145f);

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }

        private Vector2 Ponto(float fx, float fy) => new(Tela.X * fx, Tela.Y * fy);

        private Vector2 Aleatorio(float x0, float x1, float y0, float y1) =>
            new(Tela.X * Mathf.Lerp(x0, x1, (float)_rnd.NextDouble()),
                Tela.Y * Mathf.Lerp(y0, y1, (float)_rnd.NextDouble()));

        private ColorRect Quadrado(Vector2 pos, Vector2 tamanho, Color cor)
        {
            var q = new ColorRect { Position = pos, Size = tamanho, Color = cor, MouseFilter = MouseFilterEnum.Ignore };
            AddChild(q);
            _extras.Add(q);
            return q;
        }

        public void Mostrar(Contaminacao presentes)
        {
            Limpar();

            if (presentes.HasFlag(Contaminacao.Dissolvido))
            {
                _neblina = new ColorRect
                {
                    Position = Ponto(0.22f, 0.20f),
                    Size = Ponto(0.54f, 0.67f),
                    Color = new Color(0.95f, 0.82f, 0.25f, 0.30f),
                    MouseFilter = MouseFilterEnum.Ignore,
                };
                AddChild(_neblina);
            }

            Criar(presentes, Contaminacao.Pesada, 10, new Vector2(3, 3), new Color(0.42f, 0.29f, 0.17f));
            Criar(presentes, Contaminacao.Fina, 14, new Vector2(2, 2), new Color(0.72f, 0.65f, 0.48f));
            Criar(presentes, Contaminacao.MicroGrande, 6, new Vector2(3, 3), new Color(0.31f, 0.62f, 0.31f));
            Criar(presentes, Contaminacao.MicroPequeno, 12, new Vector2(2, 2), new Color(0.64f, 0.23f, 0.23f));
        }

        private void Criar(Contaminacao presentes, Contaminacao tipo, int quantidade, Vector2 tamanho, Color cor)
        {
            if (!presentes.HasFlag(tipo)) return;

            for (int i = 0; i < quantidade; i++)
            {
                var pos = Aleatorio(0.24f, 0.70f, 0.26f, 0.66f);
                var no = new ColorRect { Position = pos, Size = tamanho, Color = cor, MouseFilter = MouseFilterEnum.Ignore };
                AddChild(no);
                _itens.Add(new Item
                {
                    No = no,
                    Tipo = tipo,
                    Base = pos,
                    Fase = (float)(_rnd.NextDouble() * Mathf.Tau),
                });
            }
        }

        // Tudo flutua de leve, até ser tratado.
        public override void _Process(double delta)
        {
            if (_animando || _itens.Count == 0) return;

            _tempo += delta;
            foreach (var it in _itens)
            {
                if (it.Parado || !IsInstanceValid(it.No)) continue;
                float t = (float)_tempo * 1.6f + it.Fase;
                it.No.Position = it.Base + new Vector2(Mathf.Sin(t) * 1.2f, Mathf.Cos(t * 0.8f) * 1.2f);
            }
        }

        public void Tratar(string metodo)
        {
            PararTween();
            _animando = true;
            _tween = CreateTween().SetParallel(true);

            var removidos = RegrasPuzzleAgua.Removidos(metodo);
            float fim = 0.5f;

            switch (metodo)
            {
                case "decantacao": fim = Decantar(removidos); break;
                case "filtracao": fim = Filtrar(removidos); break;
                case "fervura": fim = Ferver(removidos); break;
                case "destilacao": fim = Destilar(); break;
            }

            // Se o dissolvido foi removido, a névoa some.
            if (_neblina != null && removidos.HasFlag(Contaminacao.Dissolvido))
                _tween.TweenProperty(_neblina, "modulate:a", 0f, 1.0).SetDelay(fim * 0.5f);

            _tween.Chain().TweenCallback(Callable.From(() => _animando = false));
        }

        // Só a sujeira pesada afunda; o resto continua boiando.
        private float Decantar(Contaminacao removidos)
        {
            float fim = 0f;
            foreach (var it in _itens)
            {
                if (!removidos.HasFlag(it.Tipo)) continue;

                var destino = Aleatorio(0.26f, 0.74f, 0.80f, 0.86f);
                float dur = 1.4f + (float)_rnd.NextDouble() * 0.5f;
                _tween.TweenProperty(it.No, "position", destino, dur)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);

                it.Base = destino;
                it.Parado = true;
                fim = Mathf.Max(fim, dur);
            }
            return fim;
        }

        // O filtro prende o que é grande; o que é pequeno passa pelos furinhos.
        private float Filtrar(Contaminacao removidos)
        {
            const float yFiltro = 0.58f;

            var filtro = Quadrado(Ponto(0.28f, yFiltro), new Vector2(Tela.X * 0.44f, 3f), new Color(0.70f, 0.78f, 0.86f));
            filtro.Modulate = new Color(1f, 1f, 1f, 0f);
            _tween.TweenProperty(filtro, "modulate:a", 1f, 0.3);

            float fim = 0.3f;
            bool algoPreso = false;

            foreach (var it in _itens)
            {
                bool preso = removidos.HasFlag(it.Tipo);
                var destino = preso
                    ? Aleatorio(0.30f, 0.70f, yFiltro - 0.05f, yFiltro - 0.01f) // fica em cima do filtro
                    : Aleatorio(0.26f, 0.74f, 0.72f, 0.84f);                    // passa pelos furinhos
                float dur = 0.9f + (float)_rnd.NextDouble() * 0.7f;

                _tween.TweenProperty(it.No, "position", destino, dur).SetDelay(0.3);

                it.Base = destino;
                it.Parado = preso;
                algoPreso |= preso;
                fim = Mathf.Max(fim, dur + 0.3f);
            }

            // O filtro vai ficando sujo.
            if (algoPreso)
                _tween.TweenProperty(filtro, "color", new Color(0.45f, 0.38f, 0.25f), 1.2).SetDelay(0.6);

            return fim;
        }

        // Bolhas e vapor; os micro-organismos morrem. Sujeira e dissolvido continuam.
        private float Ferver(Contaminacao removidos)
        {
            for (int i = 0; i < 16; i++)
            {
                var bolha = Quadrado(Aleatorio(0.30f, 0.70f, 0.70f, 0.78f), new Vector2(2, 2), new Color(1f, 1f, 1f, 0.9f));
                float atraso = (float)_rnd.NextDouble();
                _tween.TweenProperty(bolha, "position:y", Tela.Y * 0.28f, 0.7).SetDelay(atraso);
                _tween.TweenProperty(bolha, "modulate:a", 0f, 0.3).SetDelay(atraso + 0.45);
            }

            for (int i = 0; i < 8; i++)
            {
                var vapor = Quadrado(Aleatorio(0.32f, 0.68f, 0.26f, 0.30f), new Vector2(3, 3), new Color(0.85f, 0.88f, 0.92f, 0.7f));
                float atraso = 0.3f + (float)_rnd.NextDouble() * 0.9f;
                _tween.TweenProperty(vapor, "position:y", Tela.Y * 0.08f, 0.9).SetDelay(atraso);
                _tween.TweenProperty(vapor, "modulate:a", 0f, 0.5).SetDelay(atraso + 0.5);
            }

            foreach (var it in _itens.ToArray())
            {
                if (!removidos.HasFlag(it.Tipo)) continue;

                float atraso = 0.5f + (float)_rnd.NextDouble() * 0.9f;
                _tween.TweenProperty(it.No, "modulate:a", 0f, 0.3).SetDelay(atraso);

                _extras.Add(it.No);
                _itens.Remove(it);
            }

            return 1.6f;
        }

        // Tudo vira vapor, e a água limpa pinga num coletor.
        private float Destilar()
        {
            foreach (var it in _itens.ToArray())
            {
                float atraso = (float)_rnd.NextDouble() * 0.5f;
                _tween.TweenProperty(it.No, "position:y", Tela.Y * 0.10f, 1.0).SetDelay(atraso);
                _tween.TweenProperty(it.No, "modulate:a", 0f, 0.5).SetDelay(atraso + 0.6);

                _extras.Add(it.No);
                _itens.Remove(it);
            }

            var cor = new Color(0.75f, 0.92f, 1f);
            float baixo = Tela.Y * 0.90f;
            float altura = Tela.Y * 0.08f;

            var coletor = Quadrado(new Vector2(Tela.X * 0.30f, baixo), new Vector2(Tela.X * 0.40f, 0f), cor);
            _tween.TweenProperty(coletor, "size:y", altura, 1.0).SetDelay(1.0);
            _tween.TweenProperty(coletor, "position:y", baixo - altura, 1.0).SetDelay(1.0);

            for (int i = 0; i < 5; i++)
            {
                var gota = Quadrado(Ponto(0.5f + (i - 2) * 0.04f, 0.15f), new Vector2(2, 2), cor);
                float atraso = 0.8f + i * 0.2f;
                _tween.TweenProperty(gota, "position:y", Tela.Y * 0.88f, 0.6).SetDelay(atraso);
                _tween.TweenProperty(gota, "modulate:a", 0f, 0.1).SetDelay(atraso + 0.6);
            }

            return 2.0f;
        }

        private void PararTween()
        {
            if (_tween != null && _tween.IsValid()) _tween.Kill();
            _tween = null;
        }

        public void Limpar()
        {
            PararTween();

            foreach (var it in _itens)
                if (IsInstanceValid(it.No)) it.No.QueueFree();
            _itens.Clear();

            foreach (var n in _extras)
                if (IsInstanceValid(n)) n.QueueFree();
            _extras.Clear();

            if (_neblina != null && IsInstanceValid(_neblina)) _neblina.QueueFree();
            _neblina = null;
            _animando = false;
        }
    }
}