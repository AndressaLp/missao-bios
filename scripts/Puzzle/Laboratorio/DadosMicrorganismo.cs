using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Text.Json;

namespace MissaoBios.scripts.Puzzle.Laboratorio
{
    public class SintomaPaciente
    {
        public string ManchaVisual { get; set; } = "nenhuma";
        public float TemperaturaC { get; set; }
        public int FrequenciaCardiacaBpm { get; set; }
        public string SintomaExtra { get; set; } = "";
    }

    public class Microrganismo
    {
        public string Id { get; set; }
        public string Nome { get; set; }
        public string Tipo { get; set; }
        public string Formato { get; set; }
        public string Cor { get; set; }
        public string Comportamento { get; set; }
        public string PistaMetodo { get; set; }
        public string Ambiente { get; set; }
        public string MetodoCorreto { get; set; }
        public List<string> CuraIngredientes { get; set; }
        public SintomaPaciente SintomaPaciente { get; set; } = new();
    }

    public class Substancia
    {
        public string Id { get; set; }
        public string Nome { get; set; }
        public string Efeito { get; set; }
        public string Utilidade { get; set; }
    }

    public class DadosJogo
    {
        public List<Microrganismo> Microrganismos { get; set; }
        public List<Substancia> SubstanciasCura { get; set; }
        public List<AmostraAgua> AguaContaminada { get; set; }
    }

    public class AmostraEmJogo
    {
        public Microrganismo Dados;
        public bool Resolvida;
        public QualidadeResposta? Resposta;
        
        public int DicasUsadas;
    }

    public class PacienteEmJogo
    {
        public int Posicao;            // 1, 2 ou 3 (qual cama)
        public Microrganismo Dados;    // o microrganismo que contaminou o paciente
        public bool Examinado;
        public bool Curado;
        public int DicasUsadas;
        public int Tentativas;         // usado nas próximas rodadas
    }

    public class AmostraAgua
    {
        public string Id { get; set; }
        public string Nome { get; set; }
        public string Descricao { get; set; } = "";
        public string Cor { get; set; } = "#9ec9e8";
        public string Sujeira { get; set; } = "nenhuma"; // pesada, fina ou nenhuma
        public bool Dissolvido { get; set; }
        public JsonElement MicrorganismoContaminante { get; set; } // nulo, um id, uma lista de ids ou "desconhecido"
        public string MetodoCorreto { get; set; }

        public bool Desconhecido =>
            MicrorganismoContaminante.ValueKind == JsonValueKind.String
            && MicrorganismoContaminante.GetString() == "desconhecido";

        public List<string> Contaminantes()
        {
            var lista = new List<string>();
            switch (MicrorganismoContaminante.ValueKind)
            {
                case JsonValueKind.String:
                    string valor = MicrorganismoContaminante.GetString();
                    if (!string.IsNullOrEmpty(valor) && valor != "desconhecido") lista.Add(valor);
                    break;
                case JsonValueKind.Array:
                    foreach (var item in MicrorganismoContaminante.EnumerateArray())
                        if (item.ValueKind == JsonValueKind.String) lista.Add(item.GetString());
                    break;
            }
            return lista;
        }
    }

    public class AguaEmJogo
    {
        public AmostraAgua Dados;
        public bool Resolvida;
        public QualidadeResposta? Resposta;
        public int DicasUsadas;
    }
}