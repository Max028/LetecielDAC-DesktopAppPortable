using System.Globalization;

namespace LetecielDesk;

/// <summary>
/// Every user-visible string. Each T(...) lists the same text in this order:
/// Italian, English, Simplified Chinese, Japanese (first line), French, German, Spanish, Brazilian Portuguese (second line).
/// Priority: --lang=it|en|zh|ja|fr|de|es|pt on the command line, then the language chosen in the app (settings.json),
/// then Windows' display language; anything else falls back to English.
/// Strings are resolved once at startup, so changing language restarts the app.
/// </summary>
public static class L
{
    // Must stay first: static fields initialise in textual order.
    static readonly int Lang = Detect();

    static int Detect()
    {
        var forced = Environment.GetCommandLineArgs()
            .FirstOrDefault(a => a.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))?[7..];
        var chosen = Dac.AppSettings.Load().Language;
        var code = (forced ?? (chosen.Length > 0 ? chosen : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)).ToLowerInvariant();
        int index = Array.IndexOf(Dac.AppSettings.Languages, code);
        return index < 0 ? 1 : index;
    }

    /// <summary>Code of the language in use (see AppSettings.Languages).</summary>
    public static string Code => Dac.AppSettings.Languages[Lang];

    static string T(string it, string en, string zh, string ja, string fr, string de, string es, string pt) =>
        Lang switch { 0 => it, 2 => zh, 3 => ja, 4 => fr, 5 => de, 6 => es, 7 => pt, _ => en };

    /// <summary>Tag for the window's xml:lang (glyph forms for Han characters, hyphenation, quotes).</summary>
    public static readonly string Ietf = T("it-IT", "en-US", "zh-CN", "ja-JP", "fr-FR", "de-DE", "es-ES", "pt-BR");

    public static string F(string format, params object[] args) => string.Format(CultureInfo.InvariantCulture, format, args);

    // ---- window ----------------------------------------------------------------------------------
    public static readonly string Minimize = T(
        "Riduci a icona", "Minimize", "最小化", "最小化",
        "Réduire", "Minimieren", "Minimizar", "Minimizar");
    public static readonly string Maximize = T(
        "Ingrandisci", "Maximize", "最大化", "最大化",
        "Agrandir", "Maximieren", "Maximizar", "Maximizar");
    public static readonly string Restore = T(
        "Ripristina", "Restore", "还原", "元に戻す",
        "Restaurer", "Wiederherstellen", "Restaurar", "Restaurar");
    public static readonly string Close = T(
        "Chiudi", "Close", "关闭", "閉じる",
        "Fermer", "Schließen", "Cerrar", "Fechar");
    public static readonly string LanguageTitle = T(
        "Lingua", "Language", "语言", "言語",
        "Langue", "Sprache", "Idioma", "Idioma");
    public static readonly string SystemLanguage = T(
        "Lingua di sistema", "System language", "跟随系统", "システムの言語",
        "Langue du système", "Systemsprache", "Idioma del sistema", "Idioma do sistema");

    // ---- settings menu and notification area ------------------------------------------------------
    public static readonly string SettingsTitle = T(
        "Impostazioni", "Settings", "设置", "設定",
        "Paramètres", "Einstellungen", "Ajustes", "Configurações");
    public static readonly string CloseToTray = T(
        "Alla chiusura resta nell'area di notifica", "Keep running in the tray when closed", "关闭后保留在系统托盘", "閉じてもタスクトレイに常駐",
        "Rester dans la zone de notification à la fermeture", "Beim Schließen im Infobereich weiterlaufen",
        "Seguir en la bandeja al cerrar", "Continuar na bandeja ao fechar");
    public static readonly string StartWithWindows = T(
        "Avvia con Windows", "Start with Windows", "开机时启动", "Windows の起動時に開始",
        "Lancer au démarrage de Windows", "Mit Windows starten", "Iniciar con Windows", "Iniciar com o Windows");
    public static readonly string VolumeHotkeys = T(
        "Tasti rapidi volume (Ctrl+Alt+↑/↓)", "Volume hotkeys (Ctrl+Alt+↑/↓)", "音量快捷键（Ctrl+Alt+↑/↓）", "音量ホットキー（Ctrl+Alt+↑/↓）",
        "Raccourcis de volume (Ctrl+Alt+↑/↓)", "Lautstärke-Tastenkürzel (Strg+Alt+↑/↓)",
        "Atajos de volumen (Ctrl+Alt+↑/↓)", "Atalhos de volume (Ctrl+Alt+↑/↓)");
    public static readonly string ErrHotkeysTaken = T(
        "Ctrl+Alt+↑/↓ sono già usati da un'altra app.", "Ctrl+Alt+Up/Down are already used by another app.",
        "Ctrl+Alt+↑/↓ 已被其他应用占用。", "Ctrl+Alt+↑/↓ は他のアプリで使用中です。",
        "Ctrl+Alt+↑/↓ sont déjà utilisés par une autre app.", "Strg+Alt+↑/↓ werden bereits von einer anderen App verwendet.",
        "Ctrl+Alt+↑/↓ ya los usa otra app.", "Ctrl+Alt+↑/↓ já estão em uso por outro app.");
    public static readonly string TrayOpen = T(
        "Apri Leteciel Desk", "Open Leteciel Desk", "打开 Leteciel Desk", "Leteciel Desk を開く",
        "Ouvrir Leteciel Desk", "Leteciel Desk öffnen", "Abrir Leteciel Desk", "Abrir o Leteciel Desk");
    public static readonly string TrayExit = T(
        "Esci", "Exit", "退出", "終了",
        "Quitter", "Beenden", "Salir", "Sair");

    // ---- device card -----------------------------------------------------------------------------
    public static readonly string WaitingForDac = T(
        "In attesa di un DAC", "Waiting for a DAC", "等待 DAC 连接", "DAC を待機中",
        "En attente d'un DAC", "Warte auf einen DAC", "Esperando un DAC", "Aguardando um DAC");
    public static readonly string UnknownModel = T(
        "Modello non riconosciuto", "Unrecognized model", "未识别的型号", "不明なモデル",
        "Modèle non reconnu", "Unbekanntes Modell", "Modelo no reconocido", "Modelo não reconhecido");
    public static readonly string Searching = T(
        "Ricerca del DAC…", "Looking for the DAC…", "正在查找 DAC…", "DAC を検索中…",
        "Recherche du DAC…", "DAC wird gesucht…", "Buscando el DAC…", "Procurando o DAC…");
    public static readonly string ConnectDac = T(
        "Collega un DAC LETECIEL", "Connect a LETECIEL DAC", "请连接 LETECIEL DAC", "LETECIEL DAC を接続してください",
        "Branchez un DAC LETECIEL", "LETECIEL-DAC anschließen", "Conecta un DAC LETECIEL", "Conecte um DAC LETECIEL");
    public static readonly string ReadingSettings = T(
        "Lettura impostazioni…", "Reading settings…", "正在读取设置…", "設定を読み込み中…",
        "Lecture des réglages…", "Einstellungen werden gelesen…", "Leyendo ajustes…", "Lendo configurações…");
    public static readonly string Connected = T(
        "Collegato", "Connected", "已连接", "接続済み",
        "Connecté", "Verbunden", "Conectado", "Conectado");
    public static readonly string Signal = T(
        "SEGNALE", "SIGNAL", "信号", "信号",
        "SIGNAL", "SIGNAL", "SEÑAL", "SINAL");
    public static readonly string Firmware = T(
        "FIRMWARE", "FIRMWARE", "固件", "ファームウェア",
        "FIRMWARE", "FIRMWARE", "FIRMWARE", "FIRMWARE");
    public static readonly string Amplifier = T(
        "AMPLIFICATORE", "AMPLIFIER", "放大器", "アンプ",
        "AMPLIFICATEUR", "VERSTÄRKER", "AMPLIFICADOR", "AMPLIFICADOR");
    public static readonly string AmpMode = T(
        "Modo {0}", "Mode {0}", "模式 {0}", "モード {0}",
        "Mode {0}", "Modus {0}", "Modo {0}", "Modo {0}");
    public static readonly string Standby = T(
        "Standby", "Standby", "待机", "スタンバイ",
        "Veille", "Standby", "En espera", "Em espera");

    // ---- volume limit ----------------------------------------------------------------------------
    public static readonly string LimitTitle = T(
        "LIMITE DI VOLUME", "VOLUME LIMIT", "音量上限", "音量上限",
        "LIMITE DE VOLUME", "LAUTSTÄRKELIMIT", "LÍMITE DE VOLUMEN", "LIMITE DE VOLUME");
    public static readonly string LimitName = T(
        "Limite di volume", "Volume limit", "音量上限", "音量上限",
        "Limite de volume", "Lautstärkelimit", "Límite de volumen", "Limite de volume");
    public static readonly string LimitHint = T(
        "Protezione software: il volume viene riportato sotto questa soglia a ogni controllo (1 s).",
        "Software safeguard: the volume is pulled back under this limit on every check (1 s).",
        "软件保护：每次检查（1 秒）都会将音量降回此上限以下。",
        "ソフトウェア保護：確認のたび（1 秒ごと）に音量をこの上限以下に戻します。",
        "Protection logicielle : le volume est ramené sous cette limite à chaque vérification (1 s).",
        "Software-Schutz: Die Lautstärke wird bei jeder Prüfung (1 s) unter dieses Limit zurückgesetzt.",
        "Protección por software: el volumen vuelve por debajo de este límite en cada comprobación (1 s).",
        "Proteção por software: o volume volta para baixo deste limite a cada verificação (1 s).");
    public static readonly string LimitBadge = T(
        "LIMITE {0}/60", "LIMIT {0}/60", "上限 {0}/60", "上限 {0}/60",
        "LIMITE {0}/60", "LIMIT {0}/60", "LÍMITE {0}/60", "LIMITE {0}/60");

    // ---- presets ---------------------------------------------------------------------------------
    public static readonly string Presets = T(
        "PRESET", "PRESETS", "预设", "プリセット",
        "PRÉRÉGLAGES", "PRESETS", "PREAJUSTES", "PRESETS");
    public static readonly string Import = T(
        "Importa…", "Import…", "导入…", "インポート…",
        "Importer…", "Importieren…", "Importar…", "Importar…");
    public static readonly string ImportTip = T(
        "Importa un preset JSON (anche dall'app Android)", "Import a JSON preset (also from the Android app)",
        "导入 JSON 预设（也支持 Android 应用导出的文件）", "JSON プリセットをインポート（Android アプリのものも可）",
        "Importer un préréglage JSON (y compris depuis l'app Android)", "JSON-Preset importieren (auch aus der Android-App)",
        "Importar un preajuste JSON (también de la app Android)", "Importar um preset JSON (também do app Android)");
    public static readonly string Save = T(
        "Salva", "Save", "保存", "保存",
        "Enregistrer", "Speichern", "Guardar", "Salvar");
    public static readonly string PresetNameTip = T(
        "Nome del nuovo preset con le impostazioni attuali", "Name for a new preset with the current settings",
        "用当前设置新建预设的名称", "現在の設定で作成するプリセットの名前",
        "Nom du nouveau préréglage avec les réglages actuels", "Name für ein neues Preset mit den aktuellen Einstellungen",
        "Nombre del nuevo preajuste con los ajustes actuales", "Nome do novo preset com as configurações atuais");
    public static readonly string NoPresets = T(
        "Nessun preset. Regola il DAC, dai un nome e premi Salva.",
        "No presets yet. Adjust the DAC, enter a name and press Save.",
        "暂无预设。调整 DAC 后输入名称并点击保存。",
        "プリセットはまだありません。DAC を調整し、名前を入力して保存を押してください。",
        "Aucun préréglage. Réglez le DAC, saisissez un nom et cliquez sur Enregistrer.",
        "Noch keine Presets. DAC einstellen, Namen eingeben und auf Speichern klicken.",
        "Aún no hay preajustes. Ajusta el DAC, escribe un nombre y pulsa Guardar.",
        "Nenhum preset ainda. Ajuste o DAC, digite um nome e clique em Salvar.");
    public static readonly string ApplyAtStartup = T(
        "Applica all'avvio", "Apply at startup", "启动时应用", "起動時に適用",
        "Appliquer au démarrage", "Beim Start anwenden", "Aplicar al iniciar", "Aplicar ao iniciar");
    public static readonly string ExportJson = T(
        "Esporta JSON", "Export JSON", "导出 JSON", "JSON をエクスポート",
        "Exporter en JSON", "Als JSON exportieren", "Exportar JSON", "Exportar JSON");
    public static readonly string Delete = T(
        "Elimina", "Delete", "删除", "削除",
        "Supprimer", "Löschen", "Eliminar", "Excluir");
    public static readonly string ApplyPreset = T(
        "Applica il preset", "Apply preset", "应用预设", "プリセットを適用",
        "Appliquer le préréglage", "Preset anwenden", "Aplicar preajuste", "Aplicar preset");
    public static readonly string DeleteConfirm = T(
        "Eliminare il preset \"{0}\"?", "Delete the preset \"{0}\"?", "删除预设“{0}”？", "プリセット「{0}」を削除しますか？",
        "Supprimer le préréglage « {0} » ?", "Preset „{0}“ löschen?", "¿Eliminar el preajuste «{0}»?", "Excluir o preset \"{0}\"?");
    public static readonly string PresetFileFilter = T(
        "Preset JSON|*.json", "JSON preset|*.json", "JSON 预设|*.json", "JSON プリセット|*.json",
        "Préréglage JSON|*.json", "JSON-Preset|*.json", "Preajuste JSON|*.json", "Preset JSON|*.json");

    // ---- volume ----------------------------------------------------------------------------------
    public static readonly string VolumeTitle = T(
        "VOLUME", "VOLUME", "音量", "音量",
        "VOLUME", "LAUTSTÄRKE", "VOLUMEN", "VOLUME");
    public static readonly string VolumeName = T(
        "Volume", "Volume", "音量", "音量",
        "Volume", "Lautstärke", "Volumen", "Volume");
    public static readonly string VrmsTip = T(
        "Stima basata su registro e guadagno, non una misura", "Estimate from register and gain, not a measurement",
        "根据寄存器和增益估算，并非实测", "レジスタとゲインからの推定値（実測ではありません）",
        "Estimation d'après le registre et le gain, pas une mesure", "Schätzung aus Register und Gain, keine Messung",
        "Estimación según registro y ganancia, no una medición", "Estimativa a partir do registro e do ganho, não uma medição");
    public static readonly string HalfDbDown = T(
        "Abbassa di mezzo decibel", "Lower by half a decibel", "降低 0.5 dB", "0.5 dB 下げる",
        "Baisser d'un demi-décibel", "Um ein halbes Dezibel leiser", "Bajar medio decibelio", "Diminuir meio decibel");
    public static readonly string HalfDbUp = T(
        "Alza di mezzo decibel", "Raise by half a decibel", "提高 0.5 dB", "0.5 dB 上げる",
        "Monter d'un demi-décibel", "Um ein halbes Dezibel lauter", "Subir medio decibelio", "Aumentar meio decibel");
    public static readonly string VrmsNote35 = T(
        " (stima 3.5 mm)", " (3.5 mm estimate)", "（3.5 mm 估算）", "（3.5 mm 推定）",
        " (estimation 3.5 mm)", " (Schätzung 3.5 mm)", " (estimación 3.5 mm)", " (estimativa 3.5 mm)");

    // ---- gain ------------------------------------------------------------------------------------
    public static readonly string GainTitle = T(
        "GUADAGNO", "GAIN", "增益", "ゲイン",
        "GAIN", "GAIN", "GANANCIA", "GANHO");
    public static readonly string GainLow = T(
        "Basso", "Low", "低", "低",
        "Faible", "Niedrig", "Baja", "Baixo");
    public static readonly string GainLowHint = T(
        "1.0 Vrms · IEM sensibili", "1.0 Vrms · sensitive IEMs", "1.0 Vrms · 高灵敏度入耳式", "1.0 Vrms · 高感度 IEM",
        "1.0 Vrms · IEM sensibles", "1.0 Vrms · empfindliche IEMs", "1.0 Vrms · IEM sensibles", "1.0 Vrms · IEMs sensíveis");
    public static readonly string GainHigh = T(
        "Alto", "High", "高", "高",
        "Élevé", "Hoch", "Alta", "Alto");
    public static readonly string GainHighHint = T(
        "2.0 Vrms · cuffie esigenti", "2.0 Vrms · demanding headphones", "2.0 Vrms · 难推耳机", "2.0 Vrms · 鳴らしにくいヘッドホン",
        "2.0 Vrms · casques exigeants", "2.0 Vrms · anspruchsvolle Kopfhörer", "2.0 Vrms · auriculares exigentes", "2.0 Vrms · fones exigentes");

    // ---- balance ---------------------------------------------------------------------------------
    public static readonly string BalanceTitle = T(
        "BILANCIAMENTO", "BALANCE", "声道平衡", "バランス",
        "BALANCE", "BALANCE", "BALANCE", "BALANÇO");
    public static readonly string BalanceName = T(
        "Bilanciamento", "Balance", "声道平衡", "バランス",
        "Balance", "Balance", "Balance", "Balanço");
    public static readonly string Left = T(
        "S", "L", "左", "左",
        "G", "L", "I", "E");
    public static readonly string Right = T(
        "D", "R", "右", "右",
        "D", "R", "D", "D");
    public static readonly string Center = T(
        "Centro", "Center", "居中", "中央",
        "Centre", "Mitte", "Centro", "Centro");
    /// <summary>{0} = side the image leans to, {1} = attenuated side, {2} = attenuation in dB.</summary>
    public static readonly string BalanceBias = T(
        "Verso {0} · {1} −{2:0.0} dB", "Toward {0} · {1} −{2:0.0} dB", "偏{0} · {1} −{2:0.0} dB", "{0}寄り · {1} −{2:0.0} dB",
        "Vers {0} · {1} −{2:0.0} dB", "Nach {0} · {1} −{2:0.0} dB", "Hacia {0} · {1} −{2:0.0} dB", "Para {0} · {1} −{2:0.0} dB");

    // ---- LED -------------------------------------------------------------------------------------
    public static readonly string LedOn = T(
        "Acceso", "On", "开启", "点灯",
        "Allumée", "An", "Encendido", "Ligado");
    public static readonly string LedOnHint = T(
        "sempre", "always", "常亮", "常時",
        "toujours", "immer", "siempre", "sempre");
    public static readonly string LedOff = T(
        "Spento", "Off", "关闭", "消灯",
        "Éteinte", "Aus", "Apagado", "Desligado");
    public static readonly string LedOffHint = T(
        "fino al riavvio", "until restart", "直到重启", "再起動まで",
        "jusqu'au redémarrage", "bis zum Neustart", "hasta reiniciar", "até reiniciar");
    public static readonly string LedOffSavedHint = T(
        "salvato nel DAC", "saved to the DAC", "保存到 DAC", "DAC に保存",
        "enregistrée dans le DAC", "im DAC gespeichert", "guardado en el DAC", "salvo no DAC");
    public static readonly string LedSaveTip = T(
        "Scrive l'impostazione nella memoria del DAC", "Writes the setting to the DAC's memory", "将设置写入 DAC 存储", "設定を DAC のメモリに書き込みます",
        "Écrit le réglage dans la mémoire du DAC", "Schreibt die Einstellung in den Speicher des DAC",
        "Escribe el ajuste en la memoria del DAC", "Grava a configuração na memória do DAC");
    public static readonly string LedOnName = T(
        "LED acceso", "LED on", "LED 开启", "LED 点灯",
        "LED allumée", "LED an", "LED encendido", "LED ligado");
    public static readonly string LedOffName = T(
        "LED spento", "LED off", "LED 关闭", "LED 消灯",
        "LED éteinte", "LED aus", "LED apagado", "LED desligado");
    public static readonly string LedOffSavedName = T(
        "LED spento e salvato", "LED off and saved", "LED 关闭并保存", "LED 消灯（保存）",
        "LED éteinte et enregistrée", "LED aus und gespeichert", "LED apagado y guardado", "LED desligado e salvo");

    // ---- digital filter --------------------------------------------------------------------------
    public static readonly string FilterTitle = T(
        "FILTRO DIGITALE", "DIGITAL FILTER", "数字滤波器", "デジタルフィルター",
        "FILTRE NUMÉRIQUE", "DIGITALFILTER", "FILTRO DIGITAL", "FILTRO DIGITAL");
    public static readonly string Filter0Hint = T(
        "Taglio netto, ritardo minimo", "Sharp roll-off, minimal delay", "陡峭滚降，延迟最低", "急峻なロールオフ、最小遅延",
        "Coupure raide, latence minimale", "Steiler Abfall, minimale Verzögerung", "Caída abrupta, retardo mínimo", "Corte íngreme, atraso mínimo");
    public static readonly string Filter1Hint = T(
        "Fase lineare, leggero pre-ringing", "Linear phase, slight pre-ringing", "线性相位，轻微预振铃", "直線位相、わずかなプリリンギング",
        "Phase linéaire, léger pré-ringing", "Linearphasig, leichtes Pre-Ringing", "Fase lineal, ligero pre-ringing", "Fase linear, leve pre-ringing");
    public static readonly string Filter2Hint = T(
        "Pre-eco minimo, taglio dolce", "Minimal pre-echo, gentle roll-off", "预回声最小，平缓滚降", "プリエコー最小、緩やかなロールオフ",
        "Pré-écho minimal, coupure douce", "Minimales Pre-Echo, sanfter Abfall", "Pre-eco mínimo, caída suave", "Pré-eco mínimo, corte suave");
    public static readonly string Filter3Hint = T(
        "Transienti naturali, fase lineare", "Natural transients, linear phase", "瞬态自然，线性相位", "自然なトランジェント、直線位相",
        "Transitoires naturels, phase linéaire", "Natürliche Transienten, linearphasig", "Transitorios naturales, fase lineal", "Transientes naturais, fase linear");
    public static readonly string Filter4Hint = T(
        "Nessuna interpolazione, resa “analogica”", "No interpolation, “analog” character", "无插值，“模拟”听感", "補間なし、「アナログ」的な音",
        "Sans interpolation, rendu « analogique »", "Keine Interpolation, „analoger“ Klang",
        "Sin interpolación, carácter «analógico»", "Sem interpolação, caráter “analógico”");

    // ---- device errors ---------------------------------------------------------------------------
    public static readonly string ErrReadPresets = T(
        "Impossibile leggere i preset: {0}", "Cannot read presets: {0}", "无法读取预设：{0}", "プリセットを読み込めません：{0}",
        "Impossible de lire les préréglages : {0}", "Presets können nicht gelesen werden: {0}",
        "No se pueden leer los preajustes: {0}", "Não foi possível ler os presets: {0}");
    public static readonly string ErrConnectionLost = T(
        "Connessione con il DAC persa: {0}", "Lost connection to the DAC: {0}", "与 DAC 的连接已断开：{0}", "DAC との接続が切れました：{0}",
        "Connexion au DAC perdue : {0}", "Verbindung zum DAC verloren: {0}",
        "Se perdió la conexión con el DAC: {0}", "Conexão com o DAC perdida: {0}");
    public static readonly string ErrBadSettings = T(
        "Il DAC ha restituito impostazioni non valide.", "The DAC returned invalid settings.", "DAC 返回了无效设置。", "DAC が無効な設定を返しました。",
        "Le DAC a renvoyé des réglages non valides.", "Der DAC hat ungültige Einstellungen geliefert.",
        "El DAC devolvió ajustes no válidos.", "O DAC retornou configurações inválidas.");
    public static readonly string ErrLimitRejected = T(
        "Il DAC ha rifiutato il limite di volume.", "The DAC rejected the volume limit.", "DAC 拒绝了音量上限。", "DAC が音量上限を拒否しました。",
        "Le DAC a refusé la limite de volume.", "Der DAC hat das Lautstärkelimit abgelehnt.",
        "El DAC rechazó el límite de volumen.", "O DAC recusou o limite de volume.");
    public static readonly string ErrPresetNotConfirmed = T(
        "Il DAC non ha confermato tutte le impostazioni del preset.", "The DAC did not confirm every preset setting.",
        "DAC 未确认全部预设设置。", "DAC がプリセットの一部の設定を確認できませんでした。",
        "Le DAC n'a pas confirmé tous les réglages du préréglage.", "Der DAC hat nicht alle Preset-Einstellungen bestätigt.",
        "El DAC no confirmó todos los ajustes del preajuste.", "O DAC não confirmou todas as configurações do preset.");
    public static readonly string ErrConnectBeforeSave = T(
        "Collega il DAC prima di salvare un preset.", "Connect the DAC before saving a preset.",
        "请先连接 DAC 再保存预设。", "プリセットを保存する前に DAC を接続してください。",
        "Branchez le DAC avant d'enregistrer un préréglage.", "DAC vor dem Speichern eines Presets anschließen.",
        "Conecta el DAC antes de guardar un preajuste.", "Conecte o DAC antes de salvar um preset.");
    public static readonly string ErrConnectFirst = T(
        "Collega e sincronizza il DAC prima.", "Connect and sync the DAC first.", "请先连接并同步 DAC。", "先に DAC を接続して同期してください。",
        "Branchez et synchronisez d'abord le DAC.", "Zuerst den DAC anschließen und synchronisieren.",
        "Conecta y sincroniza primero el DAC.", "Conecte e sincronize o DAC primeiro.");
    public static readonly string ErrSaveSettings = T(
        "Impossibile salvare le impostazioni: {0}", "Cannot save settings: {0}", "无法保存设置：{0}", "設定を保存できません：{0}",
        "Impossible d'enregistrer les réglages : {0}", "Einstellungen können nicht gespeichert werden: {0}",
        "No se pueden guardar los ajustes: {0}", "Não foi possível salvar as configurações: {0}");
    public static readonly string ErrHidBusy = T(
        "Impossibile aprire l'interfaccia HID del DAC (è usata da un'altra app?).",
        "Cannot open the DAC's HID interface (is another app using it?).",
        "无法打开 DAC 的 HID 接口（是否被其他应用占用？）。",
        "DAC の HID インターフェースを開けません（他のアプリが使用中？）。",
        "Impossible d'ouvrir l'interface HID du DAC (utilisée par une autre app ?).",
        "Die HID-Schnittstelle des DAC lässt sich nicht öffnen (von einer anderen App belegt?).",
        "No se puede abrir la interfaz HID del DAC (¿la usa otra app?).",
        "Não foi possível abrir a interface HID do DAC (outro app está usando?).");
    public static readonly string ErrCommand = T(
        "Comando al DAC non riuscito.", "DAC command failed.", "DAC 命令执行失败。", "DAC へのコマンドに失敗しました。",
        "Échec de la commande au DAC.", "DAC-Befehl fehlgeschlagen.", "Falló el comando al DAC.", "Falha no comando ao DAC.");
    public static readonly string ErrRead = T(
        "Lettura dal DAC non riuscita.", "Reading from the DAC failed.", "从 DAC 读取失败。", "DAC からの読み取りに失敗しました。",
        "Échec de la lecture depuis le DAC.", "Lesen vom DAC fehlgeschlagen.", "Falló la lectura del DAC.", "Falha na leitura do DAC.");
    public static readonly string ErrNoReply = T(
        "Il DAC non ha risposto al comando 0x{0:X2}.", "The DAC did not answer command 0x{0:X2}.",
        "DAC 未响应命令 0x{0:X2}。", "DAC がコマンド 0x{0:X2} に応答しませんでした。",
        "Le DAC n'a pas répondu à la commande 0x{0:X2}.", "Der DAC hat auf Befehl 0x{0:X2} nicht geantwortet.",
        "El DAC no respondió al comando 0x{0:X2}.", "O DAC não respondeu ao comando 0x{0:X2}.");
    public static readonly string ErrDisconnected = T(
        "DAC scollegato.", "DAC disconnected.", "DAC 已断开。", "DAC が切断されました。",
        "DAC déconnecté.", "DAC getrennt.", "DAC desconectado.", "DAC desconectado.");

    // ---- preset validation -----------------------------------------------------------------------
    public static readonly string PvName = T(
        "Il nome deve avere 1–80 caratteri.", "The name must be 1–80 characters.", "名称须为 1–80 个字符。", "名前は 1～80 文字にしてください。",
        "Le nom doit comporter de 1 à 80 caractères.", "Der Name muss 1–80 Zeichen lang sein.",
        "El nombre debe tener entre 1 y 80 caracteres.", "O nome deve ter de 1 a 80 caracteres.");
    public static readonly string PvNameInvalid = T(
        "Nome preset non valido.", "Invalid preset name.", "预设名称无效。", "プリセット名が無効です。",
        "Nom de préréglage non valide.", "Ungültiger Preset-Name.", "Nombre de preajuste no válido.", "Nome de preset inválido.");
    public static readonly string PvNameMissing = T(
        "Nome preset mancante.", "Preset name missing.", "缺少预设名称。", "プリセット名がありません。",
        "Nom de préréglage manquant.", "Preset-Name fehlt.", "Falta el nombre del preajuste.", "Nome do preset ausente.");
    public static readonly string PvVersion = T(
        "Versione preset non supportata.", "Unsupported preset version.", "不支持的预设版本。", "対応していないプリセットのバージョンです。",
        "Version de préréglage non prise en charge.", "Nicht unterstützte Preset-Version.",
        "Versión de preajuste no compatible.", "Versão de preset não suportada.");
    public static readonly string PvVolume = T(
        "Il volume deve essere tra 0 e 60.", "Volume must be between 0 and 60.", "音量须在 0 到 60 之间。", "音量は 0～60 の範囲にしてください。",
        "Le volume doit être compris entre 0 et 60.", "Die Lautstärke muss zwischen 0 und 60 liegen.",
        "El volumen debe estar entre 0 y 60.", "O volume deve estar entre 0 e 60.");
    public static readonly string PvBalance = T(
        "Il bilanciamento deve essere tra -10 e 10.", "Balance must be between -10 and 10.", "声道平衡须在 -10 到 10 之间。", "バランスは -10～10 の範囲にしてください。",
        "La balance doit être comprise entre -10 et 10.", "Die Balance muss zwischen -10 und 10 liegen.",
        "El balance debe estar entre -10 y 10.", "O balanço deve estar entre -10 e 10.");
    public static readonly string PvFilter = T(
        "Filtro digitale non valido.", "Invalid digital filter.", "数字滤波器无效。", "デジタルフィルターが無効です。",
        "Filtre numérique non valide.", "Ungültiger Digitalfilter.", "Filtro digital no válido.", "Filtro digital inválido.");
    public static readonly string PvLed = T(
        "Modalità LED non valida.", "Invalid LED mode.", "LED 模式无效。", "LED モードが無効です。",
        "Mode LED non valide.", "Ungültiger LED-Modus.", "Modo LED no válido.", "Modo de LED inválido.");
    public static readonly string PvRegister = T(
        "Registro volume non valido.", "Invalid volume register.", "音量寄存器无效。", "音量レジスタが無効です。",
        "Registre de volume non valide.", "Ungültiges Lautstärkeregister.", "Registro de volumen no válido.", "Registro de volume inválido.");
    public static readonly string PvMismatch = T(
        "Il volume non corrisponde al registro.", "Volume does not match the register.", "音量与寄存器不匹配。", "音量がレジスタと一致しません。",
        "Le volume ne correspond pas au registre.", "Die Lautstärke passt nicht zum Register.",
        "El volumen no coincide con el registro.", "O volume não corresponde ao registro.");
    public static readonly string PvRegisterMissing = T(
        "Registro volume mancante.", "Volume register missing.", "缺少音量寄存器。", "音量レジスタがありません。",
        "Registre de volume manquant.", "Lautstärkeregister fehlt.", "Falta el registro de volumen.", "Registro de volume ausente.");
    public static readonly string PvTooLarge = T(
        "File preset troppo grande.", "Preset file is too large.", "预设文件过大。", "プリセットファイルが大きすぎます。",
        "Fichier de préréglage trop volumineux.", "Preset-Datei ist zu groß.",
        "El archivo de preajuste es demasiado grande.", "Arquivo de preset grande demais.");
    public static readonly string PvNotObject = T(
        "Il preset deve essere un oggetto JSON.", "The preset must be a JSON object.", "预设必须是 JSON 对象。", "プリセットは JSON オブジェクトである必要があります。",
        "Le préréglage doit être un objet JSON.", "Das Preset muss ein JSON-Objekt sein.",
        "El preajuste debe ser un objeto JSON.", "O preset deve ser um objeto JSON.");
    public static readonly string PvField = T(
        "Campo '{0}' mancante o non valido.", "Missing or invalid '{0}'.", "字段“{0}”缺失或无效。", "フィールド「{0}」がないか無効です。",
        "Champ « {0} » manquant ou non valide.", "Feld „{0}“ fehlt oder ist ungültig.",
        "Campo «{0}» ausente o no válido.", "Campo \"{0}\" ausente ou inválido.");
    public static readonly string PvGainBool = T(
        "'isHighGain' deve essere booleano.", "'isHighGain' must be a boolean.", "“isHighGain”必须是布尔值。", "「isHighGain」は真偽値である必要があります。",
        "« isHighGain » doit être un booléen.", "„isHighGain“ muss ein Boolean sein.",
        "«isHighGain» debe ser booleano.", "\"isHighGain\" deve ser booleano.");
}
