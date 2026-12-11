using System.Collections.Generic;
using Godot;
using MissaoBios.scripts.Managers;

namespace MissaoBios.scripts.UI
{
    public partial class TabletUI : CanvasLayer
    {
        private const string CenaMenu = "res://scenes/main/MainMenu.tscn";

        private VBoxContainer _categorias;
        private RichTextLabel _conteudo;
        private readonly List<Button> _botoesCategoria = new();

        private GameManager _gm;
        private PuzzleManager _pm;
        private DialogueManager _dm;
        private int _secaoAtual;
        private bool _jaEstavaPausado;

        // Busca sob demanda: a ordem dos autoloads não importa.
        private GameManager Gm => _gm ??= GetNodeOrNull<GameManager>("/root/GameManager");
        private PuzzleManager Pm => _pm ??= GetNodeOrNull<PuzzleManager>("/root/PuzzleManager");
        private DialogueManager Dm => _dm ??= GetNodeOrNull<DialogueManager>("/root/DialogueManager");

        public override void _Ready()
        {
            Layer = 18; // acima das telas dos puzzles (16)
            ProcessMode = ProcessModeEnum.Always;
            Visible = false;

            _categorias = ObterNo<VBoxContainer>("Control/Tablet/Categorias");
            _conteudo = ObterNo<RichTextLabel>("Control/Tablet/Conteudo");

            var fechar = ObterNo<Button>("Control/Tablet/BotaoFechar");
            if (fechar != null) fechar.Pressed += Fechar;

            if (_conteudo != null)
            {
                _conteudo.BbcodeEnabled = true;
                _conteudo.ScrollActive = true;
            }

            CriarBotoesDeCategoria();
        }

        private T ObterNo<T>(string caminho) where T : Node
        {
            var no = GetNodeOrNull<T>(caminho);
            if (no == null) GD.PrintErr($"[TabletUI] Nó não encontrado: '{caminho}'");
            return no;
        }

        private void CriarBotoesDeCategoria()
        {
            if (_categorias == null) return;

            var grupo = new ButtonGroup();
            for (int i = 0; i < RegrasTablet.Secoes.Count; i++)
            {
                int indice = i;
                var botao = new Button
                {
                    Text = RegrasTablet.Secoes[i].Titulo,
                    ToggleMode = true,
                    ButtonGroup = grupo,
                    CustomMinimumSize = new Vector2(65, 14),
                };
                botao.AddThemeFontSizeOverride("font_size", 8);
                botao.Pressed += () => MostrarSecao(indice);

                _categorias.AddChild(botao);
                _botoesCategoria.Add(botao);
            }
        }

        private void MostrarSecao(int indice)
        {
            if (_conteudo == null || Gm == null || Pm == null) return;

            _secaoAtual = Mathf.Clamp(indice, 0, RegrasTablet.Secoes.Count - 1);
            if (_secaoAtual < _botoesCategoria.Count) _botoesCategoria[_secaoAtual].ButtonPressed = true;

            _conteudo.Text = RegrasTablet.Secoes[_secaoAtual].Gerar(Gm, Pm);
            _conteudo.ScrollToLine(0);
        }

        public void Abrir()
        {
            if (Visible || Gm == null || !Gm.TabletLiberado) return;
            if (Dm != null && Dm.EmDialogo) return;

            // Se já houver uma tela de puzzle aberta (jogo pausado), o tablet abre por cima e devolve o estado ao fechar.
            _jaEstavaPausado = GetTree().Paused;
            GetTree().Paused = true;

            MostrarSecao(_secaoAtual);
            Visible = true;
            AudioManager.Tocar(this, "tablet");
        }

        public void Fechar()
        {
            if (!Visible) return;
            Visible = false;
            GetTree().Paused = _jaEstavaPausado;
        }

        // _Input roda antes de _UnhandledInput: o ESC fecha o tablet antes de fechar a tela que está por baixo.
        public override void _Input(InputEvent @event)
        {
            if (Visible && @event.IsActionPressed("ui_cancel"))
            {
                Fechar();
                GetViewport().SetInputAsHandled();
                return;
            }

            if (InputMap.HasAction("tablet") && @event.IsActionPressed("tablet")
                && GetTree().CurrentScene?.SceneFilePath != CenaMenu)
            {
                if (Visible) Fechar(); else Abrir();
                GetViewport().SetInputAsHandled();
            }
        }
    }
}