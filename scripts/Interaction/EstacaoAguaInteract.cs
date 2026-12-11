using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MissaoBios.scripts.Managers;
using MissaoBios.scripts.UI;

namespace MissaoBios.scripts.Interaction
{
    public partial class EstacaoAguaInteract : Interactable
    {
        public override void Interagir()
        {
            var gm = GetNode<GameManager>("/root/GameManager");
            var dm = GetNode<DialogueManager>("/root/DialogueManager");

            if (!gm.MissaoConcluida("falar_ryan"))
            {
                dm.IniciarFalas("Uma estação de tratamento de água.", "Melhor falar com o Ryan antes de mexer nela.");
                return;
            }

            var ui = GetNodeOrNull<AguaUI>("/root/AguaUIAutoload");
            if (ui == null)
            {
                GD.PrintErr("[Estação] Autoload 'AguaUIAutoload' não encontrado (Project Settings → Autoload).");
                dm.IniciarFalas("A estação de tratamento não está funcionando agora.");
                return;
            }

            ui.Abrir();
        }
    }
}