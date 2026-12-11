using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MissaoBios.scripts.Managers;
using MissaoBios.scripts.Interaction;

namespace MissaoBios.scripts.NPC
{
    public partial class NPCRyanAgua : Interactable
    {
        public override void _Ready() => CorpoSolido.Garantir(this);

        public override void Interagir()
        {
            var pm = GetNode<PuzzleManager>("/root/PuzzleManager");
            var dm = GetNode<DialogueManager>("/root/DialogueManager");
            var gm = GetNode<GameManager>("/root/GameManager");

            var amostras = pm.AmostrasAgua;
            bool todas = amostras.Count == 3 && amostras.All(a => a.Resolvida);

            if (!gm.MissaoConcluida("falar_ryan"))
            {
                AoFinalizar(dm, () => gm.ConcluirMissao("falar_ryan"));
                dm.IniciarDialogo("ryan_intro");
            }
            else if (todas && !pm.RodadaAguaFinalizada)
            {
                // Terminou uma rodada (a primeira ou uma repetição): o Ryan encerra.
                pm.RodadaAguaFinalizada = true;
                bool primeiraVez = !gm.Puzzle3Concluido;
                if (primeiraVez)
                {
                    gm.Puzzle3Concluido = true;
                    gm.AvancarProgresso(33f); // só na primeira vez; com os outros dois, fecha em 100
                }

                AoFinalizar(dm, () => gm.ConcluirMissao("concluir_agua"));
                dm.IniciarDialogo(primeiraVez ? "ryan_conclusao" : "ryan_replay_conclusao");
            }
            else if (todas)
            {
                dm.IniciarDialogoComEscolha("ryan_pergunta_repetir", "Sim", "Não", querRepetir =>
                {
                    if (querRepetir) ComecarNovaRodada(pm, dm, gm);
                    else dm.IniciarDialogo("ryan_replay_nao");
                });
            }
            else if (gm.Puzzle3Concluido && !amostras.Any(a => a.Resolvida))
            {
                dm.IniciarDialogo("ryan_replay_lembrete");
            }
            else
            {
                dm.IniciarDialogo("ryan_lembrete");
            }
        }

        private static void ComecarNovaRodada(PuzzleManager pm, DialogueManager dm, GameManager gm)
        {
            gm.ZerarPontosDoPuzzle("puzzle3");   // a nova tentativa substitui a anterior
            pm.ReiniciarRodadaAgua();            // novas amostras serão sorteadas ao abrir a estação
            gm.ReabrirMissoes("analisar_agua", "concluir_agua", "Analise as amostras de água (0/3)");
            dm.IniciarDialogo("ryan_replay_inicio");
        }

        private static void AoFinalizar(DialogueManager dm, Action acao)
        {
            void Handler()
            {
                dm.DialogoEncerrado -= Handler;
                acao();
            }
            dm.DialogoEncerrado += Handler;
        }
    }
}