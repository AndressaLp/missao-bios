using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MissaoBios.scripts.Managers;
using MissaoBios.scripts.Puzzle.Laboratorio;
using MissaoBios.scripts.Puzzle.Enfermaria;
using MissaoBios.scripts.Puzzle.Agua;

namespace MissaoBios.scripts.UI
{
    public class SecaoTablet
    {
        public string Titulo;
        public Func<GameManager, PuzzleManager, string> Gerar;
    }

    public static class RegrasTablet
    {
        private const string Dourado = "#ffd966";

        // Cada item vira um botão no menu do tablet.
        public static readonly List<SecaoTablet> Secoes = new()
        {
            new SecaoTablet { Titulo = "Aprender", Gerar = (gm, pm) => TextoAprender },
            new SecaoTablet { Titulo = "Palavras", Gerar = (gm, pm) => TextoPalavras() },
            new SecaoTablet { Titulo = "Microrganismos", Gerar = MicroOrganismos },
            new SecaoTablet { Titulo = "Ingredientes", Gerar = Ingredientes },
            new SecaoTablet { Titulo = "Pacientes", Gerar = Pacientes },
            new SecaoTablet { Titulo = "Água", Gerar = Agua },
        };

        private static string T(string titulo) => $"[color={Dourado}]{titulo}[/color]";

        private static readonly string TextoAprender = string.Join("\n", new[]
        {
            T("O que são microrganismos?"),
            "Seres vivos tão pequenininhos que só dá para ver no microscópio. Alguns fazem mal, outros ajudam!",
            "",
            T("Bactéria"),
            "Tem uma só célula e se multiplica sozinha. Algumas causam doenças, mas outras ajudam, como as do iogurte.",
            "",
            T("Vírus"),
            "É ainda menor que a bactéria. Só se multiplica dentro de outra célula, o hospedeiro.",
            "",
            T("Protozoário"),
            "Também tem uma só célula, mas é bem maior. Vive na água e em lugares úmidos.",
            "",
            T("Como eliminar?"),
            "Calor: destrói as células de muitos microrganismos. Por isso fervemos a água!",
            "Luz ultravioleta (UV): estraga as instruções dentro deles, e eles não se multiplicam mais.",
            "Desinfetante: quebra a capinha que protege o microrganismo.",
            "Filtro: prende o que é maior que os furinhos. Os bem pequenininhos passam.",
            "",
            T("Sintomas"),
            "Febre: o corpo esquenta para combater o invasor.",
            "Coração acelerado: o corpo está trabalhando mais.",
            "Manchas: a pele reage à infecção.",
            "",
            T("Remédios"),
            "Antibacteriano combate bactérias, antiviral combate vírus e antiparasitário combate protozoários. Os outros ingredientes aliviam os sintomas.",
        });

        private static readonly (string Palavra, string Explicacao)[] Glossario =
        {
            ("Batimentos", "Quantas vezes o coração bate por minuto. Acelerado é mais rápido que o normal."),
            ("Camada protetora", "A \"casquinha\" que envolve e protege o microrganismo."),
            ("Célula", "A menor parte de um ser vivo. Bactérias e protozoários têm uma só."),
            ("Condensar", "Quando o vapor esfria e volta a ser líquido."),
            ("Contaminação", "Quando microrganismos que fazem mal chegam a um lugar, à água ou a uma pessoa."),
            ("Decantação", "Deixar a água parada para a sujeira pesada afundar."),
            ("Desidratação", "Falta de água no corpo."),
            ("Desinfetante", "Produto que destrói microrganismos, como o cloro."),
            ("Destilação", "A água vira vapor e depois volta a ser líquida, deixando para trás o que estava dissolvido."),
            ("Dissolvido", "Misturado na água de um jeito que não dá para ver nem filtrar, como o sal."),
            ("Evaporar", "Virar vapor."),
            ("Fadiga", "Cansaço forte, sem energia."),
            ("Febre", "Temperatura do corpo acima de 38 °C. O corpo esquenta para combater o invasor."),
            ("Filtro", "Uma peneira de furinhos minúsculos: prende o que é maior que os furos."),
            ("Flagelo", "Uma caudinha fininha que alguns micro-organismos balançam para nadar."),
            ("Hospedeiro", "O ser vivo (ou a célula) onde um vírus entra para se multiplicar."),
            ("Luz ultravioleta (UV)", "Luz que não enxergamos. Ela estraga as instruções dentro dos microrganismos."),
            ("Multiplicar", "Fazer cópias de si mesmo: um vira dois, dois viram quatro..."),
            ("Palpitação", "Sentir o coração bater forte ou rápido demais."),
            ("Potável", "Água limpa e segura para beber."),
            ("Scanner", "Aparelho que examina a água e mostra o que há nela."),
            ("Sedimento", "A sujeira que afunda e fica no fundo."),
            ("Sintoma", "Sinal de que algo está errado no corpo, como febre ou dor."),
            ("Tontura", "Sensação de que tudo está girando."),
        };

        private static string TextoPalavras() =>
            string.Join("\n\n", Glossario.Select(g => $"[color={Dourado}]{g.Palavra}[/color]\n{g.Explicacao}"));

        // Micro-organismos descobertos na ordem em que apareceram
        private static string MicroOrganismos(GameManager gm, PuzzleManager pm)
        {
            if (gm.Descobertas.Count == 0)
                return "Nenhum microrganismo descoberto ainda.\nAnalise amostras no Laboratório e examine pacientes na Enfermaria!";

            var blocos = new List<string>();
            foreach (var d in gm.Descobertas.Values)
            {
                var m = pm.ObterMicrorganismo(d.MicrorganismoId);
                if (m == null) continue;

                var linhas = new List<string>
                {
                    $"{Icone(m.Id)}[color={Dourado}]{m.Nome}[/color] ({RegrasPuzzleEnfermaria.TipoAmigavel(m.Tipo)})",
                    $"Aparência: {Minuscula(m.Formato)}, {Minuscula(m.Cor)}.",
                    $"Vive em: {Minuscula(m.Ambiente)}.",
                    m.Comportamento,
                    d.Metodo
                        ? $"Como eliminar: {RegrasPuzzleLaboratorio.NomeAmigavel(m.MetodoCorreto).ToLower()}."
                        : "Como eliminar: ainda não descoberto.",
                };
                if (d.Cura)
                    linhas.Add($"Remédio: {NomeSubstancia(pm, m.CuraIngredientes[0])} + {NomeSubstancia(pm, m.CuraIngredientes[1])}.");

                blocos.Add(string.Join("\n", linhas));
            }
            return string.Join("\n\n", blocos);
        }

        // Ingredientes na ordem em que foram encontrados
        private static string Ingredientes(GameManager gm, PuzzleManager pm)
        {
            if (gm.IngredientesVistos.Count == 0)
                return "Nenhum ingrediente visto ainda.\nProcure os frascos pela estação!";

            var blocos = new List<string>();
            foreach (string id in gm.IngredientesVistos)
            {
                var s = pm.ObterSubstancia(id);
                if (s == null) continue;

                string cor = RegrasPuzzleEnfermaria.CorDaSubstancia(id).ToHtml(false);
                blocos.Add($"[bgcolor=#{cor}]  [/bgcolor] [color={Dourado}]{s.Nome}[/color]\nEfeito: {s.Efeito.ToLower()}.\n{s.Utilidade}.");
            }
            return string.Join("\n\n", blocos);
        }

        // Pacientes: sintomas e como foi curado
        private static string Pacientes(GameManager gm, PuzzleManager pm)
        {
            if (gm.Casos.Count == 0)
                return "Nenhum paciente examinado ainda.\nVisite a Enfermaria!";

            var blocos = new List<string>();
            foreach (var c in gm.Casos)
            {
                var m = pm.ObterMicrorganismo(c.MicrorganismoId);
                if (m == null) continue;

                var s = m.SintomaPaciente;
                string nome = RegrasPuzzleEnfermaria.NomesPacientes[Math.Clamp(c.Posicao - 1, 0, 2)];

                string sinais = $"Temperatura {Num(s.TemperaturaC)} °C" + (s.TemperaturaC >= 38f ? " (febre)" : "")
                              + $"; coração {s.FrequenciaCardiacaBpm}/min" + (s.FrequenciaCardiacaBpm >= 110 ? " (acelerado)" : "") + ".";
                string sintoma = $"Sintoma: {Minuscula(s.SintomaExtra)}." + (s.ManchaVisual != "nenhuma" ? $" Manchas {s.ManchaVisual}s." : "");
                string cura = c.Curado
                    ? $"Cura: {NomeSubstancia(pm, m.CuraIngredientes[0])} + {NomeSubstancia(pm, m.CuraIngredientes[1])}."
                    : "Cura: ainda não descoberta.";

                blocos.Add(string.Join("\n", new[]
                {
                    $"[color={Dourado}]{nome}[/color] (rodada {c.Rodada})",
                    sinais,
                    sintoma,
                    $"Exame: {m.Nome} ({RegrasPuzzleEnfermaria.TipoAmigavel(m.Tipo)}).",
                    cura,
                }));
            }
            return string.Join("\n\n", blocos);
        }

        private static string Icone(string id)
        {
            string icone = $"res://assets/art/microrganismos/icones/{id}.png";
            string desenho = $"res://assets/art/microrganismos/{id}.png";
            string caminho = ResourceLoader.Exists(icone) ? icone : (ResourceLoader.Exists(desenho) ? desenho : null);
            return caminho == null ? "" : $"[img=14x14]{caminho}[/img] ";
        }

        private static string Minuscula(string s) =>
            string.IsNullOrEmpty(s) ? "" : char.ToLower(s[0]) + s.Substring(1);

        private static string Num(float valor) => valor.ToString("0.0").Replace('.', ',');

        private static string NomeSubstancia(PuzzleManager pm, string id) => pm.ObterSubstancia(id)?.Nome ?? id;

        private static readonly string TextoComoPurificar = string.Join("\n", new[]
        {
            T("Como purificar a água"),
            "Decantar: deixar a água parada para a sujeira pesada afundar.",
            "Filtrar: o filtro prende a sujeira fininha e os microrganismos grandes.",
            "Ferver: o calor destrói os microrganismos pequeninhos, como bactérias e vírus.",
            "Destilar: a água vira vapor e volta a ser líquida, deixando para trás o que estava dissolvido.",
            "",
            T("Qual escolher?"),
            "Leia o relatório do scanner e comece pelo mais difícil de tirar:",
            "1. Tem coisa dissolvida? Destilar.",
            "2. Tem microrganismo pequeno (bactéria ou vírus)? Ferver.",
            "3. Tem microrganismo grande ou sujeira fininha? Filtrar.",
            "4. Só sujeira pesada? Decantar.",
        });

        // Água: estudo + amostras já analisadas (na ordem em que apareceram)
        private static string Agua(GameManager gm, PuzzleManager pm)
        {
            var blocos = new List<string> { TextoComoPurificar, T("Amostras analisadas") };

            if (gm.AguasAnalisadas.Count == 0)
            {
                blocos.Add("Nenhuma ainda. Visite a Sala da Água!");
                return string.Join("\n\n", blocos);
            }

            foreach (string id in gm.AguasAnalisadas)
            {
                var a = pm.ObterAgua(id);
                if (a == null) continue;

                blocos.Add($"[color={Dourado}]{a.Nome}[/color]\n{RegrasPuzzleAgua.Relatorio(a, pm)}\nMétodo: {RegrasPuzzleAgua.NomeAmigavel(a.MetodoCorreto).ToLower()}.");
            }
            return string.Join("\n\n", blocos);
        }
    }
}