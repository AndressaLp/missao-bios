using System.Collections.Generic;
using System.Linq;
using Godot;
using MissaoBios.scripts.Managers;
using MissaoBios.scripts.Puzzle.Laboratorio;
using MissaoBios.scripts.Puzzle.Agua;

namespace MissaoBios.scripts.UI
{
    public partial class AguaUI : CanvasLayer
    {
        private static readonly string[] NomesAmostras = { "Água A", "Água B", "Água C" };

        private CanvasItem _telaSelecao;
        private readonly Button[] _botoesAmostra = new Button[3];
        private Button _botaoFechar;

        private CanvasItem _telaDescricao;
        private Label _labelNome;
        private Label _labelDescricao;
        private TextureRect _imagem;
        private AnimacaoAgua _animacaoAgua;
        private Button _botaoVoltar;
        private Button _botaoDica;
        private Button _botaoTablet;
        private CanvasItem _painelRyan;
        private Label _labelRyan;
        private readonly Button[] _botoesOpcao = new Button[3];

        private PuzzleManager _puzzleManager;
        private GameManager _gameManager;

        private int _amostraAtual = -1;
        private bool _respondida;
        private List<OpcaoMetodo> _opcoesAtuais = new();
        private Tween _efeito;
        private Vector2 _posicaoOriginal;
        private bool _tintar = true;

        public override void _Ready()
        {
            Layer = 16;
            ProcessMode = ProcessModeEnum.Always; // botões funcionam com o jogo pausado
            Visible = false;

            _telaSelecao = ObterNo<CanvasItem>("Painel/TelaSelecao");
            _telaDescricao = ObterNo<CanvasItem>("Painel/TelaDescricao");

            _botaoFechar = ObterNo<Button>("Painel/TelaSelecao/BotaoFechar");
            if (_botaoFechar != null) _botaoFechar.Pressed += Fechar;

            _botaoVoltar = ObterNo<Button>("Painel/TelaDescricao/BotaoVoltar");
            if (_botaoVoltar != null) _botaoVoltar.Pressed += VoltarParaSelecao;

            _botaoDica = ObterNo<Button>("Painel/TelaDescricao/BotaoDica");
            if (_botaoDica != null) _botaoDica.Pressed += PedirDica;

            _botaoTablet = ObterNo<Button>("Painel/BotaoTablet");
            if (_botaoTablet != null) _botaoTablet.Pressed += AbrirTablet;

            for (int i = 0; i < 3; i++)
            {
                int indice = i; // cópia local: o clique precisa lembrar qual botão é
                _botoesAmostra[i] = ObterNo<Button>($"Painel/TelaSelecao/BotaoAmostra{i + 1}");
                if (_botoesAmostra[i] != null) _botoesAmostra[i].Pressed += () => AbrirAmostra(indice);

                _botoesOpcao[i] = ObterNo<Button>($"Painel/TelaDescricao/BotaoOpcao{i + 1}");
                if (_botoesOpcao[i] != null) _botoesOpcao[i].Pressed += () => EscolherOpcao(indice);
            }

            _labelNome = ObterNo<Label>("Painel/TelaDescricao/PainelInfo/LabelNome");
            _labelDescricao = ObterNo<Label>("Painel/TelaDescricao/PainelInfo/LabelDescricao");
            _imagem = ObterNo<TextureRect>("Painel/TelaDescricao/FundoLente/ImagemAgua");
            _painelRyan = ObterNo<CanvasItem>("Painel/TelaDescricao/PainelRyan");
            _labelRyan = ObterNo<Label>("Painel/TelaDescricao/PainelRyan/LabelRyan");

            if (_imagem != null)
            {
                _posicaoOriginal = _imagem.Position;
                // a animação fica dentro do FundoLente, desenhado por cima da água.
                if (_imagem.GetParent() is Control fundo)
                {
                    _animacaoAgua = new AnimacaoAgua { Name = "Animacao" };
                    fundo.AddChild(_animacaoAgua);
                }
                else
                {
                    GD.PrintErr("[AguaUI] 'FundoLente' não encontrado: sem animação do processo.");
                }
            }

            _puzzleManager = GetNodeOrNull<PuzzleManager>("/root/PuzzleManager");
            _gameManager = GetNodeOrNull<GameManager>("/root/GameManager");

            IgnorarCliquesDecorativos(this); // painéis e imagens não "roubam" o clique dos botões
        }

        private T ObterNo<T>(string caminho) where T : Node
        {
            var no = GetNodeOrNull<T>(caminho);
            if (no == null) GD.PrintErr($"[AguaUI] Nó não encontrado: '{caminho}'");
            return no;
        }

        private static void IgnorarCliquesDecorativos(Node no)
        {
            foreach (Node filho in no.GetChildren())
            {
                if (filho is Control c && filho is not BaseButton)
                    c.MouseFilter = Control.MouseFilterEnum.Ignore;
                IgnorarCliquesDecorativos(filho);
            }
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (!Visible || !@event.IsActionPressed("ui_cancel")) return;

            if (_telaDescricao.Visible) VoltarParaSelecao();
            else Fechar();
            GetViewport().SetInputAsHandled();
        }

        public void Abrir()
        {
            if (!_puzzleManager.GarantirRodadaAguaIniciada() || _puzzleManager.AmostrasAgua.Count < 3)
            {
                GD.PrintErr("[AguaUI] Sem 3 amostras de água sorteadas (confira o JSON).");
                return;
            }

            GetNodeOrNull<CanvasItem>("Painel")?.Show();
            AtualizarBotaoTablet();
            MostrarSelecao();
            Visible = true;
            GetTree().Paused = true;
        }

        private void MostrarSelecao()
        {
            _amostraAtual = -1;
            _telaDescricao.Visible = false;
            _telaSelecao.Visible = true;

            for (int i = 0; i < 3; i++)
            {
                var amostra = _puzzleManager.AmostrasAgua[i];
                _botoesAmostra[i].Text = amostra.Resolvida ? $"{NomesAmostras[i]} (feita)" : NomesAmostras[i];
                _botoesAmostra[i].Disabled = amostra.Resolvida;
            }
        }

        private void AbrirAmostra(int indice)
        {
            _amostraAtual = indice;
            _respondida = false;
            var dados = _puzzleManager.AmostrasAgua[indice].Dados;

            _labelNome.Text = $"{NomesAmostras[indice]}: como purificar?";
            _labelDescricao.Text = RegrasPuzzleAgua.Relatorio(dados, _puzzleManager);
            AplicarVisualAgua(dados);
            _animacaoAgua?.Mostrar(RegrasPuzzleAgua.Presentes(dados, _puzzleManager)); // o jogador VÊ o que há na água

            _opcoesAtuais = RegrasPuzzleAgua.GerarOpcoes(dados);
            for (int i = 0; i < 3; i++)
            {
                _botoesOpcao[i].Text = RegrasPuzzleAgua.NomeAmigavel(_opcoesAtuais[i].Metodo);
                _botoesOpcao[i].Disabled = false;
            }

            AtualizarDicas(); // se o jogador já pediu dicas e voltou, elas continuam valendo

            _telaSelecao.Visible = false;
            _telaDescricao.Visible = true;
        }

        private void AplicarVisualAgua(AmostraAgua a)
        {
            ParaEfeito();

            if(_imagem == null) return;

            if (_imagem.Texture == null)
            {
                var img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
                img.Fill(Colors.White);
                _imagem.Texture = ImageTexture.CreateFromImage(img);
            }

            _imagem.Visible = true;
            _tintar = true;
            _imagem.Modulate = Color.FromHtml(a.Cor);
        }

        private void PedirDica()
        {
            if (_respondida || _amostraAtual < 0) return;

            var amostra = _puzzleManager.AmostrasAgua[_amostraAtual];
            if (amostra.DicasUsadas >= RegrasPuzzleAgua.MaxDicas) return;

            amostra.DicasUsadas++;
            AtualizarDicas();
        }

        private void AtualizarDicas()
        {
            var amostra = _puzzleManager.AmostrasAgua[_amostraAtual];
            int usadas = amostra.DicasUsadas;

            if (usadas == 0)
            {
                if (_painelRyan != null) _painelRyan.Visible = false;
            }
            else
            {
                var linhas = new List<string>();
                for (int n = 1; n <= usadas; n++)
                    linhas.Add($"Dica {n} (-{RegrasPuzzleAgua.CustoPorDica:0} pts): {RegrasPuzzleAgua.TextoDica(amostra.Dados, n)}");
                MostrarRyan(string.Join("\n", linhas));
            }

            if (usadas >= RegrasPuzzleAgua.MaxDicas)
            {
                int idx = _opcoesAtuais.FindIndex(o => o.Qualidade == QualidadeResposta.Errada);
                if (idx >= 0)
                {
                    _botoesOpcao[idx].Disabled = true;
                    _botoesOpcao[idx].Text = "(descartada)";
                }
            }

            int restantes = RegrasPuzzleAgua.MaxDicas - usadas;
            _botaoDica.Text = $"Dica ({restantes})";
            _botaoDica.Disabled = restantes <= 0 || _respondida;
        }

        private void MostrarRyan(string texto)
        {
            if (_painelRyan != null) _painelRyan.Visible = true;
            if (_labelRyan != null) _labelRyan.Text = "Ryan: " + texto;
        }

        private void EscolherOpcao(int indiceOpcao)
        {
            if (_respondida || _amostraAtual < 0) return;
            _respondida = true;

            var amostra = _puzzleManager.AmostrasAgua[_amostraAtual];
            var opcao = _opcoesAtuais[indiceOpcao];
            amostra.Resolvida = true;
            amostra.Resposta = opcao.Qualidade;
            AudioManager.Resultado(this, opcao.Qualidade);
            AudioManager.Tocar(this, "agua");

            float pontos = RegrasPuzzleAgua.PontosFinais(opcao.Qualidade, amostra.DicasUsadas);
            _gameManager.AlterarPontuacao(pontos, "puzzle3");
            _gameManager.RegistrarAguaAnalisada(amostra.Dados.Id);

            string veredito = opcao.Qualidade switch
            {
                QualidadeResposta.Correta => "Correto!",
                QualidadeResposta.Parcial => "Quase!",
                _ => "Não foi dessa vez.",
            };
            string sinal = pontos >= 0 ? "+" : "";
            bool descontou = RegrasPuzzleAgua.Pontos(opcao.Qualidade) > 0 && amostra.DicasUsadas > 0;
            string extra = descontou
                ? $" (dicas: -{amostra.DicasUsadas * RegrasPuzzleAgua.CustoPorDica:0})"
                : "";

            _labelNome.Text = amostra.Dados.Nome; // agora o nome real aparece
            _labelDescricao.Text = $"{veredito} {sinal}{pontos:0} pontos{extra}";
            MostrarRyan(RegrasPuzzleAgua.Explicacao(amostra.Dados, opcao.Qualidade));

            foreach (var b in _botoesOpcao) b.Disabled = true;
            _botaoDica.Disabled = true;

            // O processo acontece na tela: cada método tira da água só o que realmente tira.
            var presentes = RegrasPuzzleAgua.Presentes(amostra.Dados, _puzzleManager);
            _animacaoAgua?.Tratar(opcao.Metodo);
            EfeitoResposta(opcao.Metodo, opcao.Qualidade, RegrasPuzzleAgua.FracaoRemovida(presentes, opcao.Metodo));

            int feitas = _puzzleManager.AmostrasAgua.Count(a => a.Resolvida);
            _gameManager.DefinirTextoMissao("analisar_agua", $"Analise as amostras de água ({feitas}/3)");
            if (feitas >= 3) _gameManager.ConcluirMissao("analisar_agua");

            GetNodeOrNull<SaveManager>("/root/SaveManager")?.SalvarProgresso();
        }

        private void ParaEfeito()
        {
            if (_efeito != null && _efeito.IsValid()) _efeito.Kill();
            _efeito = null;
            if (_imagem != null) _imagem.Rotation = 0f;
        }

        // A cor da água mostra o que sobrou: limpa se tudo saiu, meio suja se saiu só uma parte.
        private void EfeitoResposta(string metodo, QualidadeResposta qualidade, float removido)
        {
            if (_imagem == null || !_imagem.Visible) return;
            ParaEfeito();

            Color original = _imagem.Modulate;
            Color alvo = original;

            if (_tintar)
            {
                // Água limpa = azul médio, que aparece bem sobre o fundo claro da lente.
                var limpa = new Color(0.45f, 0.75f, 1.0f);
                alvo = original.Lerp(limpa, removido);
                if (qualidade == QualidadeResposta.Errada)
                    alvo = alvo.Lerp(new Color(0.55f, 0.65f, 0.30f), 0.4f); // fica estranha
            }
            alvo.A = 1f; // nunca fica transparente

            _imagem.PivotOffset = _imagem.Size / 2f;

            _efeito = CreateTween();
            _efeito.TweenInterval(1.0); // espera o processo animado
            _efeito.TweenProperty(_imagem, "modulate", alvo, 0.8);

            if (qualidade != QualidadeResposta.Errada)
            {
                for (int i = 0; i < 3; i++)
                {
                    _efeito.TweenProperty(_imagem, "rotation", 0.04f, 0.04);
                    _efeito.TweenProperty(_imagem, "rotation", -0.04f, 0.04);
                }
                _efeito.TweenProperty(_imagem, "rotation", 0f, 0.04);

                if (metodo == "fervura")
                {
                    // errou usando calor: a água vira vapor e some (e volta, para dar tempo de ler)
                    _efeito.TweenProperty(_imagem, "modulate:a", 0.1f, 0.6);
                    _efeito.TweenInterval(0.4);
                    _efeito.TweenProperty(_imagem, "modulate:a", 1.0f, 0.5);
                }
            }
        }

        private void VoltarParaSelecao()
        {
            ParaEfeito();
            _animacaoAgua?.Limpar();
            MostrarSelecao();
        }

        private void Fechar()
        {
            ParaEfeito();
            _animacaoAgua?.Limpar();
            Visible = false;
            GetTree().Paused = false;
        }

        private void AbrirTablet() => GetNodeOrNull<TabletUI>("/root/TabletUIAutoload")?.Abrir();

        private void AtualizarBotaoTablet()
        {
            if (_botaoTablet != null && _gameManager != null) _botaoTablet.Visible = _gameManager.TabletLiberado;
        }
    }
}