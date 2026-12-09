using System.Collections.Generic;
using System.Globalization;

namespace AcLightsOut
{
    /// <summary>UI text in Portuguese (Brazil) and English.</summary>
    internal static class Strings
    {
        public const string Portuguese = "pt";
        public const string English = "en";

        private static readonly Dictionary<string, string> Pt = new Dictionary<string, string>
        {
            { "subtitle", "Escolha como o seu ar-condicionado Samsung liga. Fica salvo na nuvem do SmartThings: este app não precisa ficar aberto." },
            { "language", "Idioma" },
            { "step1", "Conectar ao SmartThings" },
            { "step1Sub", "Cole um token pessoal do SmartThings. Ele não é salvo." },
            { "tokenPlaceholder", "Cole o token aqui" },
            { "donate", "Me paga uma cerveja" },
            { "secondsValue", "{0} s" },
            { "demoMode", "Demonstração: nada foi enviado." },
            { "demoOldRule", "Regra antiga do LED" },
            { "token", "Token" },
            { "connect", "Conectar" },
            { "tokenLink", "Gerar um token" },
            { "tokenNote", "Vale 24 horas. Só é preciso para mudar as configurações." },
            { "step2", "Ar-condicionado" },
            { "step2Sub", "O aparelho que a automação vai controlar." },
            { "notConnected", "Conecte para ver os seus aparelhos." },
            { "conflict", "Outra automação também mexe no LED deste ar: {0}. Remova para não brigarem." },
            { "removeOther", "Remover a outra" },
            { "step3", "Toda vez que o ar ligar" },
            { "step3Sub", "Aplicado só no instante em que ele liga. Depois, mude o que quiser." },
            { "display", "LED / visor" },
            { "beep", "Bipe" },
            { "mode", "Modo" },
            { "special", "Modo especial" },
            { "temperature", "Temperatura" },
            { "fan", "Velocidade do vento" },
            { "direction", "Direção do vento" },
            { "delay", "Esperar após ligar" },
            { "seconds", "segundos" },
            { "keep", "Não mudar" },
            { "displayOff", "Apagado" },
            { "displayOn", "Aceso" },
            { "displaySwitch", "Escolher no app SmartThings (interruptor)" },
            { "beepOff", "Mudo" },
            { "beepOn", "Ligado" },
            { "airflowLocked", "WindFree controla o vento sozinho." },
            { "switchHint", "Troque pelo interruptor \"{0}\" no app SmartThings (agora: {1})." },
            { "switchNew", "Ao salvar, um interruptor \"{0}\" aparece no app SmartThings." },
            { "save", "Salvar e deixar fixo" },
            { "applyNow", "Aplicar agora" },
            { "remove", "Remover automação" },
            { "ready", "Pronto." },
            { "connecting", "Conectando..." },
            { "loading", "Lendo o ar-condicionado..." },
            { "saving", "Salvando na nuvem do SmartThings..." },
            { "saved", "Salvo! Vale na próxima vez que o ar ligar." },
            { "applying", "Enviando para o ar..." },
            { "applied", "Enviado ao ar." },
            { "removing", "Removendo..." },
            { "removed", "Automação removida." },
            { "nothingToRemove", "Não há automação deste app para este ar." },
            { "foundRule", "Automação salva encontrada e carregada." },
            { "noRule", "Ainda não há automação salva para este ar." },
            { "noAc", "Nenhum ar-condicionado encontrado nesta conta." },
            { "needToken", "Cole o token do SmartThings primeiro." },
            { "nothingSelected", "Escolha pelo menos uma coisa para o ar fazer ao ligar." },
            { "err401", "Token inválido ou vencido. Ele vale 24 horas: gere outro." },
            { "err403", "O token não tem permissão. Ao gerar, marque todas as opções de Aparelhos, Locais e Regras." },
            { "errNetwork", "Não deu para falar com o SmartThings. Confira a internet." },
            { "errGeneric", "O SmartThings recusou: {0}" },
            { "confirmRemove", "Remover a automação deste ar? Ele volta a ligar do jeito de fábrica." },
            { "confirmRemoveOther", "Remover a automação \"{0}\"? Ela não foi criada por este app." },
            { "switchLabel", "{0}: LED aceso ao ligar" },
            { "now", "Agora" },
            { "on", "ligado" },
            { "off", "desligado" },
            { "ledOn", "LED aceso" },
            { "ledOff", "LED apagado" },
            { "beepIsOn", "bipe ligado" },
            { "beepIsOff", "bipe mudo" },
            { "fanWord", "vento" },
            { "mode.auto", "Automático" }, { "mode.cool", "Frio" }, { "mode.dry", "Desumidificar" },
            { "mode.wind", "Ventilar" }, { "mode.heat", "Quente" },
            { "special.off", "Desligado" }, { "special.windFree", "WindFree" }, { "special.windFreeSleep", "WindFree + dormir" },
            { "special.sleep", "Dormir" }, { "special.quiet", "Silencioso" }, { "special.smart", "Econômico" },
            { "special.speed", "Máx. (rápido)" },
            { "fan.auto", "Automático" }, { "fan.low", "Baixo" }, { "fan.medium", "Médio" },
            { "fan.high", "Alto" }, { "fan.turbo", "Turbo" },
            { "direction.fixed", "Fixo" }, { "direction.vertical", "Vertical" },
            { "direction.horizontal", "Horizontal" }, { "direction.all", "Todas as direções" },
            { "demoDevice", "Ar do quarto" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "subtitle", "Choose how your Samsung air conditioner starts up. Saved in the SmartThings cloud: this app doesn't need to stay open." },
            { "language", "Language" },
            { "step1", "Connect to SmartThings" },
            { "step1Sub", "Paste a SmartThings personal access token. It is never stored." },
            { "tokenPlaceholder", "Paste your token here" },
            { "donate", "Buy me a beer" },
            { "secondsValue", "{0} s" },
            { "demoMode", "Demo mode: nothing was sent." },
            { "demoOldRule", "Old display rule" },
            { "token", "Token" },
            { "connect", "Connect" },
            { "tokenLink", "Create a token" },
            { "tokenNote", "Valid for 24 hours. Only needed while changing settings." },
            { "step2", "Air conditioner" },
            { "step2Sub", "The unit the automation will control." },
            { "notConnected", "Connect to see your devices." },
            { "conflict", "Another automation also changes this AC's display: {0}. Remove it so they don't fight." },
            { "removeOther", "Remove it" },
            { "step3", "Every time the AC turns on" },
            { "step3Sub", "Applied only at the moment it turns on. Change anything afterwards." },
            { "display", "Display light" },
            { "beep", "Beep" },
            { "mode", "Mode" },
            { "special", "Special mode" },
            { "temperature", "Temperature" },
            { "fan", "Fan speed" },
            { "direction", "Air direction" },
            { "delay", "Wait after power-on" },
            { "seconds", "seconds" },
            { "keep", "Don't change" },
            { "displayOff", "Off" },
            { "displayOn", "On" },
            { "displaySwitch", "Pick in the SmartThings app (switch)" },
            { "beepOff", "Muted" },
            { "beepOn", "On" },
            { "airflowLocked", "WindFree controls the airflow itself." },
            { "switchHint", "Flip the \"{0}\" switch in the SmartThings app (now: {1})." },
            { "switchNew", "Saving adds a \"{0}\" switch to the SmartThings app." },
            { "save", "Save and keep it" },
            { "applyNow", "Apply now" },
            { "remove", "Remove automation" },
            { "ready", "Ready." },
            { "connecting", "Connecting..." },
            { "loading", "Reading the air conditioner..." },
            { "saving", "Saving to the SmartThings cloud..." },
            { "saved", "Saved! Applies next time the AC turns on." },
            { "applying", "Sending to the AC..." },
            { "applied", "Sent to the AC." },
            { "removing", "Removing..." },
            { "removed", "Automation removed." },
            { "nothingToRemove", "This AC has no automation from this app." },
            { "foundRule", "Found and loaded the saved automation." },
            { "noRule", "No automation saved for this AC yet." },
            { "noAc", "No air conditioners found in this account." },
            { "needToken", "Paste your SmartThings token first." },
            { "nothingSelected", "Pick at least one thing for the AC to do at power-on." },
            { "err401", "Invalid or expired token. Tokens last 24 hours: create a new one." },
            { "err403", "The token lacks permissions. When creating it, tick every Devices, Locations and Rules option." },
            { "errNetwork", "Couldn't reach SmartThings. Check your internet connection." },
            { "errGeneric", "SmartThings refused: {0}" },
            { "confirmRemove", "Remove this AC's automation? It goes back to starting the factory way." },
            { "confirmRemoveOther", "Remove the \"{0}\" automation? It wasn't created by this app." },
            { "switchLabel", "{0}: display on at power-on" },
            { "now", "Now" },
            { "on", "on" },
            { "off", "off" },
            { "ledOn", "display on" },
            { "ledOff", "display off" },
            { "beepIsOn", "beep on" },
            { "beepIsOff", "beep muted" },
            { "fanWord", "fan" },
            { "mode.auto", "Auto" }, { "mode.cool", "Cool" }, { "mode.dry", "Dry" },
            { "mode.wind", "Fan only" }, { "mode.heat", "Heat" },
            { "special.off", "Off" }, { "special.windFree", "WindFree" }, { "special.windFreeSleep", "WindFree sleep" },
            { "special.sleep", "Sleep" }, { "special.quiet", "Quiet" }, { "special.smart", "Eco" },
            { "special.speed", "Max (fast)" },
            { "fan.auto", "Auto" }, { "fan.low", "Low" }, { "fan.medium", "Medium" },
            { "fan.high", "High" }, { "fan.turbo", "Turbo" },
            { "direction.fixed", "Fixed" }, { "direction.vertical", "Up and down" },
            { "direction.horizontal", "Left and right" }, { "direction.all", "All directions" },
            { "demoDevice", "Bedroom AC" }
        };

        public static string Language { get; set; }

        static Strings()
        {
            Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == Portuguese ? Portuguese : English;
        }

        public static string T(string key)
        {
            var table = Language == Portuguese ? Pt : En;
            string value;
            return table.TryGetValue(key, out value) ? value : key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, T(key), args);
        }

        /// <summary>Friendly name for a SmartThings value such as "medium"; falls back to the raw value.</summary>
        public static string Value(string group, string value)
        {
            if (value == null)
            {
                return "?";
            }
            var text = T(group + "." + value);
            return text == group + "." + value ? value : text;
        }
    }
}
