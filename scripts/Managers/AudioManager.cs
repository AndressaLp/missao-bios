using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using System.Text.Json;
using MissaoBios.scripts.Puzzle.Laboratorio;

namespace MissaoBios.scripts.Managers
{

    public partial class AudioManager : Node
    {
        private const string PastaMusica = "res://assets/audio/music/";
        private const string PastaSfx = "res://assets/audio/sfx/";
        private static readonly string[] Extensoes = { ".ogg", ".wav", ".mp3" };

        private const float VolumeMusicaDb = -20f; // a música fica mais baixa que os efeitos
        private const float VolumeSfxDb = -17f;
        private const int MaxSfxSimultaneos = 1;

        private AudioStreamPlayer _musica;
        private readonly List<AudioStreamPlayer> _sfxPlayers = new();
        private readonly Dictionary<string, AudioStream> _cache = new();
        private string _musicaAtual = "";
        private Tween _fade;
        private int _proximoSfx;

        public bool SomAtivado { get; private set; } = true;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always; // toca mesmo com telas de puzzle abertas (jogo pausado)

            _musica = new AudioStreamPlayer { VolumeDb = VolumeMusicaDb };
            AddChild(_musica);

            for (int i = 0; i < MaxSfxSimultaneos; i++)
            {
                var player = new AudioStreamPlayer { VolumeDb = VolumeSfxDb };
                AddChild(player);
                _sfxPlayers.Add(player);
            }

            GetTree().NodeAdded += AoNoAdicionado;
            LigarCliques(GetTree().Root);
        }

        public static void Tocar(Node quem, string id) =>
        quem.GetNodeOrNull<AudioManager>("/root/AudioManager")?.TocarSom(id);

        public static void Musica(Node quem, string id) =>
            quem.GetNodeOrNull<AudioManager>("/root/AudioManager")?.TocarMusica(id);

        public static void Resultado(Node quem, QualidadeResposta qualidade) =>
            quem.GetNodeOrNull<AudioManager>("/root/AudioManager")?.TocarResultado(qualidade);


        public void AlternarSom()
        {
            SomAtivado = !SomAtivado;
            int busIndex = AudioServer.GetBusIndex("Master");
            AudioServer.SetBusMute(busIndex, !SomAtivado);
        }

        private void AoNoAdicionado(Node no)
        {
            if (no is BaseButton botao) LigarBotao(botao);
        }

        private void LigarCliques(Node no)
        {
            if (no is BaseButton botao) LigarBotao(botao);
            foreach (Node filho in no.GetChildren()) LigarCliques(filho);
        }

        private void LigarBotao(BaseButton botao)
        {
            if (botao.HasMeta("clique_ligado")) return; // evita som duplo
            botao.SetMeta("clique_ligado", true);
            botao.Pressed += () => TocarSom("clique");
        }

        public void TocarMusica(string id)
        {
            if (id == _musicaAtual) return; // trocar de sala não reinicia a música
            _musicaAtual = id;

            var stream = Carregar(PastaMusica, id);

            if (_fade != null && _fade.IsValid()) _fade.Kill();
            _fade = CreateTween();

            if (_musica.Playing)
                _fade.TweenProperty(_musica, "volume_db", -40f, 0.4); // some devagar

            _fade.TweenCallback(Callable.From(() =>
            {
                _musica.Stop();
                if (stream == null) return; // sem arquivo: fica em silêncio

                ConfigurarLoop(stream);
                _musica.Stream = stream;
                _musica.VolumeDb = -40f;
                _musica.Play();
            }));

            if (stream != null)
                _fade.TweenProperty(_musica, "volume_db", VolumeMusicaDb, 0.2); // aparece devagar
        }

        private static void ConfigurarLoop(AudioStream stream)
        {
            if (stream is AudioStreamOggVorbis ogg) ogg.Loop = true;
            else if (stream is AudioStreamMP3 mp3) mp3.Loop = true;
        }

        private AudioStream Carregar(string pasta, string id)
        {
            string chave = pasta + id;
            if (_cache.TryGetValue(chave, out var guardado)) return guardado;

            AudioStream stream = null;
            foreach (string ext in Extensoes)
            {
                string caminho = chave + ext;
                if (ResourceLoader.Exists(caminho))
                {
                    stream = GD.Load<AudioStream>(caminho);
                    break;
                }
            }

            _cache[chave] = stream;
            return stream;
        }

        public void TocarSom(string id)
        {
            if (!SomAtivado) return;

            var stream = Carregar(PastaSfx, id);
            if (stream == null) return; // sem arquivo: silêncio, sem erro

            var player = _sfxPlayers[_proximoSfx];
            _proximoSfx = (_proximoSfx + 1) % _sfxPlayers.Count;
            player.Stream = stream;
            player.Play();
        }

        public void TocarResultado(QualidadeResposta qualidade)
        {
            switch (qualidade)
            {
                case QualidadeResposta.Correta: TocarSom("acerto"); break;
                case QualidadeResposta.Parcial: TocarSom("parcial"); break;
                default: TocarSom("erro"); break;
            }
        }
    }
}