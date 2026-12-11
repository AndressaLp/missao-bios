using System;
using System.Linq;
using Godot;
using MissaoBios.scripts.Managers;

namespace MissaoBios.scripts.UI
{
    public partial class RelatorioFinalUI : CanvasLayer
    {
        private const string CenaMenu = "res://scenes/main/MainMenu.tscn";

        private Control _paginaRelatorio;
        private Control _paginaFim;
        private Label _labelAprendiz;
        private Label _labelPontuacao;
        private Label _labelClassificacao;
        private Label _labelDetalhes;
        private Label _labelFim;
        private Button _botaoContinuar;

        private GameManager _gm;
        private DialogueManager _dm;
        private bool _jaEstavaPausado;

        // Busca sob demanda: a ordem dos autoloads não importa.
        private GameManager Gm => _gm ??= GetNodeOrNull<GameManager>("/root/GameManager");
        private DialogueManager Dm => _dm ??= GetNodeOrNull<DialogueManager>("/root/DialogueManager");

        public override void _Ready()
        {
            Layer = 19; // acima do tablet (18)
            ProcessMode = ProcessModeEnum.Always;
            Visible = false;

            _paginaRelatorio = ObterNo<Control>("Control/PaginaRelatorio");
            _paginaFim = ObterNo<Control>("Control/PaginaFim");
            _labelAprendiz = ObterNo<Label>("Control/PaginaRelatorio/LabelAprendiz");
            _labelPontuacao = ObterNo<Label>("Control/PaginaRelatorio/LabelPontuacao");
            _labelClassificacao = ObterNo<Label>("Control/PaginaRelatorio/LabelClassificacao");
            _labelDetalhes = ObterNo<Label>("Control/PaginaRelatorio/LabelDetalhes");
            _labelFim = ObterNo<Label>("Control/PaginaFim/LabelFim");

            _botaoContinuar = ObterNo<Button>("Control/PaginaRelatorio/BotaoContinuar");
            if (_botaoContinuar != null) _botaoContinuar.Pressed += AoClicarContinuar;

            var menu = ObterNo<Button>("Control/PaginaFim/BotaoMenu");
            if (menu != null) menu.Pressed += IrAoMenu;

            var continuar = ObterNo<Button>("Control/PaginaFim/BotaoContinuarJogo");
            if (continuar != null) continuar.Pressed += Fechar;
        }

        private T ObterNo<T>(string caminho) where T : Node
        {
            var no = GetNodeOrNull<T>(caminho);
            if (no == null) GD.PrintErr($"[RelatorioFinalUI] Nó não encontrado: '{caminho}'");
            return no;
        }

        public override void _Input(InputEvent @event)
        {
            if (!Visible || !@event.IsActionPressed("ui_cancel")) return;
            Fechar();
            GetViewport().SetInputAsHandled();
        }

        public void Abrir()
        {
            if (Visible || Gm == null) return;
            if (Dm != null && Dm.EmDialogo) return;

            _jaEstavaPausado = GetTree().Paused;
            GetTree().Paused = true;

            MostrarRelatorio();
            Visible = true;
        }

        private void MostrarRelatorio()
        {
            float pontos = Gm.Pontuacao;
            var perfil = GetNodeOrNull<SaveManager>("/root/SaveManager")?.PerfilAtivo;

            _labelAprendiz.Text = perfil != null ? $"Pesquisador(a): {perfil.Nome}" : "Pesquisador(a)";
            _labelPontuacao.Text = $"Pontuação final: {pontos:0} / 100";
            _labelClassificacao.Text = $"Classificação: {Classificacao(pontos)}";

            var tempo = TimeSpan.FromSeconds(Gm.TempoTotalSegundos);
            _labelDetalhes.Text = string.Join("\n", new[]
            {
                "Estação Bios restaurada!",
                $"Microrganismos estudados: {Gm.Descobertas.Count}",
                $"Pacientes curados: {Gm.Casos.Count(c => c.Curado)}",
                $"Amostras de água purificadas: {Gm.AguasAnalisadas.Count}",
                $"Tempo de missão: {(int)tempo.TotalMinutes}:{tempo.Seconds:00}",
            });

            _botaoContinuar.Text = Gm.RelatorioRecebido ? "Fechar" : "Concluir missão";
            _paginaRelatorio.Visible = true;
            _paginaFim.Visible = false;
        }

        private static string Classificacao(float pontos)
        {
            if (pontos >= 90f) return "Mestre da Ciência";
            if (pontos >= 70f) return "Cientista Expert";
            if (pontos >= 40f) return "Cientista";
            return "Aprendiz Dedicado";
        }

        // Aqui acontece a finalização do jogo. Quando você tiver a cena final, ela entra no lugar da página de fim.
        private void AoClicarContinuar()
        {
            if (Gm.RelatorioRecebido)
            {
                Fechar();
                return;
            }

            AudioManager.Tocar(this, "final");
            Gm.RelatorioRecebido = true;
            Gm.ConcluirMissao("receber_relatorio");
            GetNodeOrNull<SaveManager>("/root/SaveManager")?.SalvarProgresso();

            if (_labelFim != null)
                _labelFim.Text = "Você restaurou a Estação Bios e ajudou a salvar os cientistas de Vitta.\nObrigado por jogar!\nO que deseja fazer agora: continuar explorando ou voltar ao menu?";

            _paginaRelatorio.Visible = false;
            _paginaFim.Visible = true;
        }

        private void IrAoMenu()
        {
            Visible = false;
            GetTree().Paused = false;
            GetTree().ChangeSceneToFile(CenaMenu);
        }

        private void Fechar()
        {
            Visible = false;
            GetTree().Paused = _jaEstavaPausado;
        }
    }
}