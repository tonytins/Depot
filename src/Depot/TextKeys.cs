namespace Depot;

/// <summary>
/// The keys of Depot's words in <c>uitext/english.dir/_100_depot.cst</c>, in the table's order. Every key here is in the
/// table and every key in the table is here, which a test checks.
/// </summary>
public static class TextKeys
{
    // The window's title
    public const string AppName = "app name";
    public const string TitleDocument = "title document";
    public const string TitleDocumentEdited = "title document edited";
    public const string TitleInGame = "title in game";

    // The title bar
    public const string BarMenuTip = "bar menu tip";
    public const string BarUndo = "bar undo";
    public const string BarUndoTip = "bar undo tip";
    public const string BarRedo = "bar redo";
    public const string BarRedoTip = "bar redo tip";
    public const string BarNoAppearance = "bar no appearance";
    public const string BarAppearance = "bar appearance";
    public const string BarAppearanceTip = "bar appearance tip";
    public const string BarGameAppearanceTip = "bar game appearance tip";
    public const string BarPlay = "bar play";
    public const string BarStop = "bar stop";
    public const string BarPlayTip = "bar play tip";
    public const string BarStopTip = "bar stop tip";
    public const string WindowMinimize = "window minimize";
    public const string WindowMaximize = "window maximize";
    public const string WindowRestore = "window restore";
    public const string WindowClose = "window close";

    // The menus
    public const string MenuFile = "menu file";
    public const string MenuEdit = "menu edit";
    public const string MenuInsert = "menu insert";
    public const string MenuArrange = "menu arrange";
    public const string MenuView = "menu view";
    public const string MenuGame = "menu game";
    public const string MenuHelp = "menu help";
    public const string ItemOpen = "item open";
    public const string ItemOpenOther = "item open other";
    public const string ItemNew = "item new";
    public const string ItemNewGame = "item new game";
    public const string ItemNewWindow = "item new window";
    public const string ItemNewPanel = "item new panel";
    public const string ItemNewDrawer = "item new drawer";
    public const string ItemNewShell = "item new shell";
    public const string ItemNewScene = "item new scene";
    public const string ItemNewScript = "item new script";
    public const string ItemOpenScene = "item open scene";
    public const string ItemOpenItsGame = "item open its game";
    public const string ItemSave = "item save";
    public const string ItemSaveAs = "item save as";
    public const string ItemSaveAll = "item save all";
    public const string ItemCloseTab = "item close tab";
    public const string ItemCloseWindow = "item close window";
    public const string ItemQuit = "item quit";
    public const string ItemUndo = "item undo";
    public const string ItemRedo = "item redo";
    public const string ItemDuplicate = "item duplicate";
    public const string ItemDelete = "item delete";
    public const string ItemScene = "item scene";
    public const string ItemChooseScene = "item choose scene";
    public const string ItemBringForward = "item bring forward";
    public const string ItemSendBackward = "item send backward";
    public const string ItemMoveIn = "item move in";
    public const string ItemMoveOut = "item move out";
    public const string ItemLook = "item look";
    public const string ItemAppearance = "item appearance";
    public const string ItemChooseAppearance = "item choose appearance";
    public const string ItemNoAppearance = "item no appearance";
    public const string ItemGuide = "item guide";
    public const string ItemZoom = "item zoom";
    public const string ItemBackdrop = "item backdrop";
    public const string ItemShowText = "item show text";
    public const string ItemShowScript = "item show script";
    public const string ItemShowLog = "item show log";
    public const string ItemExpandPane = "item expand pane";
    public const string ItemNextTab = "item next tab";
    public const string ItemPreviousTab = "item previous tab";
    public const string ItemAddPictures = "item add pictures";
    public const string ItemPlay = "item play";
    public const string ItemStop = "item stop";
    public const string ItemGameSettings = "item game settings";
    public const string ItemOpenFolder = "item open folder";

    // What Add and Insert offer besides controls, which go by their element's name
    public const string PartPicture = "part picture";
    public const string PartToolbarItem = "part toolbar item";
    public const string PartTitleField = "part title field";

    // The looks the canvas draws in
    public const string LookDepot = "look depot";
    public const string LookDepotLight = "look depot light";
    public const string LookStandard = "look standard";
    public const string LookStandardLight = "look standard light";

    // The panes
    public const string PaneOutline = "pane outline";
    public const string PaneFiles = "pane files";
    public const string FilesAdd = "files add";
    public const string FilesAddTip = "files add tip";
    public const string FilesDocuments = "files documents";
    public const string FilesPictures = "files pictures";
    public const string FilesFonts = "files fonts";
    public const string FilesAppearanceGroup = "files appearance group";
    public const string FilesData = "files data";
    public const string FilesStart = "files start";
    public const string FilesMistake = "files mistake";
    public const string PaneInspector = "pane inspector";
    public const string PaneAdd = "pane add";
    public const string TrayTip = "tray tip";
    public const string OutlineSpace = "outline space";
    public const string TabClose = "tab close";
    public const string OfferGame = "offer game";
    public const string OfferGameOpen = "offer game open";
    public const string OfferGameNotNow = "offer game not now";
    public const string CanvasNoDocument = "canvas no document";
    public const string CanvasNoRenderer = "canvas no renderer";
    public const string HintNoDocument = "hint no document";
    public const string HintScript = "hint script";
    public const string HintUis = "hint uis";
    public const string HintUnreadable = "hint unreadable";
    public const string HintGameFile = "hint game file";
    public const string HintSelect = "hint select";

    // The bar under the canvas
    public const string CanvasBarZoom = "canvas bar zoom";
    public const string CanvasBarZoomTip = "canvas bar zoom tip";
    public const string CanvasBarBackdrop = "canvas bar backdrop";
    public const string CanvasBarBackdropTip = "canvas bar backdrop tip";
    public const string CanvasBarText = "canvas bar text";
    public const string CanvasBarTextTip = "canvas bar text tip";
    public const string CanvasBarScript = "canvas bar script";
    public const string CanvasBarScriptTip = "canvas bar script tip";
    public const string CanvasBarExpandTip = "canvas bar expand tip";
    public const string CanvasBarExpand = "canvas bar expand";
    public const string ScriptNoneYet = "script none yet";
    public const string ScriptUnsavedDocument = "script unsaved document";
    public const string ScriptScene = "script scene";
    public const string ScriptUis = "script uis";
    public const string CanvasBarLog = "canvas bar log";
    public const string CanvasBarLogTip = "canvas bar log tip";
    public const string ZoomFit = "zoom fit";
    public const string ZoomFitPercent = "zoom fit percent";
    public const string ZoomPercent = "zoom percent";
    public const string BackdropDark = "backdrop dark";
    public const string BackdropLight = "backdrop light";
    public const string CanvasInto = "canvas into";
    public const string CanvasAround = "canvas around";

    // The inspector
    public const string GroupIdentity = "group identity";
    public const string GroupPlace = "group place";
    public const string GroupFrame = "group frame";
    public const string GroupText = "group text";
    public const string GroupAppearance = "group appearance";
    public const string GroupBehaviour = "group behaviour";
    public const string GroupOffsets = "group offsets";
    public const string GroupOther = "group other";
    public const string InspectorOtherNote = "inspector other note";
    public const string InspectorRequired = "inspector required";
    public const string InspectorDefault = "inspector default";
    public const string InspectorPlace = "inspector place";
    public const string InspectorMoveUp = "inspector move up";
    public const string InspectorMoveDown = "inspector move down";
    public const string InspectorMoveLeft = "inspector move left";
    public const string InspectorMoveRight = "inspector move right";
    public const string InspectorMoveEarlier = "inspector move earlier";
    public const string InspectorMoveLater = "inspector move later";
    public const string InspectorWidthInColumn = "inspector width in column";
    public const string InspectorWidthInRow = "inspector width in row";
    public const string InspectorHeightOfWords = "inspector height of words";
    public const string InspectorSelectFirst = "inspector select first";
    public const string InspectorProperties = "inspector properties";
    public const string InspectorOfferedNote = "inspector offered note";
    public const string InspectorOpenScene = "inspector open scene";
    public const string InspectorNeedsNumber = "inspector needs number";
    public const string InspectorScript = "inspector script";
    public const string InspectorOnPress = "inspector on press";
    public const string InspectorOnChange = "inspector on change";
    public const string InspectorOnSubmit = "inspector on submit";
    public const string InspectorScriptLine = "inspector script line";
    public const string InspectorAddToScript = "inspector add to script";

    // The status bar
    public const string StatusStart = "status start";
    public const string StatusUis = "status uis";
    public const string StatusSaved = "status saved";
    public const string StatusSavedUnreadable = "status saved unreadable";
    public const string StatusSavedGameUnplayable = "status saved game unplayable";
    public const string StatusSavedAll = "status saved all";
    public const string StatusChangedOutside = "status changed outside";
    public const string StatusOpenedGame = "status opened game";
    public const string StatusOpenedOutside = "status opened outside";
    public const string StatusOpenOutsideFailed = "status open outside failed";
    public const string StatusScriptOutside = "status script outside";
    public const string StatusScriptExists = "status script exists";
    public const string StatusPicturesAdded = "status pictures added";
    public const string StatusPicturesAddedMany = "status pictures added many";
    public const string StatusPicturesFailed = "status pictures failed";
    public const string StatusFolderUnreadable = "status folder unreadable";
    public const string StatusSaveAsOpen = "status save as open";
    public const string StatusRefused = "status refused";
    public const string StatusSceneUnsaved = "status scene unsaved";
    public const string StatusSceneOutside = "status scene outside";
    public const string StatusSceneNot = "status scene not";
    public const string StatusSceneInside = "status scene inside";
    public const string StatusAppearanceRefused = "status appearance refused";
    public const string StatusAppearanceRefusedNone = "status appearance refused none";
    public const string StatusUnsavedFailed = "status unsaved failed";
    public const string StatusPictureUnreadable = "status picture unreadable";
    public const string StatusGuideFailed = "status guide failed";
    public const string StatusIgnored = "status ignored";
    public const string StatusMissingImages = "status missing images";
    public const string StatusMissingString = "status missing string";
    public const string StatusMissingStrings = "status missing strings";
    public const string StatusUisPart = "status uis part";
    public const string StatusUisParts = "status uis parts";
    public const string StatusUntitled = "status untitled";
    public const string StatusSize = "status size";
    public const string StatusTab = "status tab";
    public const string StatusPane = "status pane";
    public const string StatusTabPane = "status tab pane";
    public const string StatusShowLine = "status show line";
    public const string StatusShowLineTip = "status show line tip";
    public const string StatusShowScriptLine = "status show script line";
    public const string StatusPlaying = "status playing";
    public const string StatusPlayed = "status played";
    public const string StatusPlayerMissing = "status player missing";
    public const string StatusPlayerFailed = "status player failed";
    public const string StatusPlayerQuit = "status player quit";

    // The welcome window
    public const string WelcomeRecent = "welcome recent";
    public const string WelcomeNone = "welcome none";
    public const string WelcomeOpen = "welcome open";
    public const string WelcomeRemove = "welcome remove";
    public const string WelcomeRemoveFailed = "welcome remove failed";
    public const string WelcomeGameName = "welcome game name";
    public const string WelcomeGame = "welcome game";
    public const string WelcomeWindow = "welcome window";
    public const string WelcomePanel = "welcome panel";
    public const string WelcomeDrawer = "welcome drawer";
    public const string WelcomeShell = "welcome shell";
    public const string WelcomeToday = "welcome today";
    public const string WelcomeYesterday = "welcome yesterday";
    public const string WelcomeMissing = "welcome missing";

    // Choosing files
    public const string ChooseDocument = "choose document";
    public const string ChooseAppearance = "choose appearance";
    public const string ChooseSaveAs = "choose save as";
    public const string ChoosePictures = "choose pictures";
    public const string ChooseScene = "choose scene";
    public const string ChooseNewScript = "choose new script";
    public const string FilesInterface = "files interface";
    public const string FilesUix = "files uix";
    public const string FilesUis = "files uis";
    public const string FilesAppearance = "files appearance";
    public const string FilesPicturesType = "files pictures type";
    public const string FilesDepot = "files depot";

    // Unsaved changes
    public const string UnsavedTitle = "unsaved title";
    public const string UnsavedQuestion = "unsaved question";
    public const string UnsavedQuestions = "unsaved questions";
    public const string UnsavedNote = "unsaved note";
    public const string UnsavedSave = "unsaved save";
    public const string UnsavedDontSave = "unsaved dont save";
    public const string UnsavedCancel = "unsaved cancel";
    public const string UnsavedThisDocument = "unsaved this document";
    public const string ChangedTitle = "changed title";
    public const string ChangedQuestion = "changed question";
    public const string ChangedNote = "changed note";
    public const string ChangedUseTheirs = "changed use theirs";
    public const string ChangedKeepMine = "changed keep mine";

    // Documents
    public const string DocumentMissing = "document missing";
    public const string DocumentTooLarge = "document too large";
    public const string DocumentUnreadable = "document unreadable";
    public const string DocumentNotUtf8 = "document not utf8";
    public const string DocumentUnsaved = "document unsaved";
    public const string DocumentChangedOutside = "document changed outside";
    public const string DocumentUntitled = "document untitled";
    public const string DocumentNotUis = "document not uis";

    // Games
    public const string GameUnreadable = "game unreadable";
    public const string GameNotAGame = "game not a game";
    public const string GameTooNew = "game too new";
    public const string GameRoot = "game root";
    public const string GameVersion = "game version";
    public const string GameName = "game name";
    public const string GameId = "game id";
    public const string GameStart = "game start";
    public const string GameMode = "game mode";
    public const string GameOutside = "game outside";
    public const string GameMissing = "game missing";
    public const string GameIconNotPng = "game icon not png";
    public const string GameLabelName = "game label name";
    public const string GameLabelId = "game label id";
    public const string GameIdTip = "game id tip";
    public const string GameLabelIcon = "game label icon";
    public const string GameLabelStart = "game label start";
    public const string GameLabelAppearance = "game label appearance";
    public const string GameLabelMode = "game label mode";
    public const string GameNone = "game none";
    public const string GameDark = "game dark";
    public const string GameLight = "game light";
    public const string GameNeedsName = "game needs name";
    public const string NewGameTitle = "new game title";
    public const string NewGameName = "new game name";
    public const string NewGameIn = "new game in";
    public const string NewGameFrom = "new game from";
    public const string NewGameStarter = "new game starter";
    public const string NewGameEmpty = "new game empty";
    public const string NewGameSize = "new game size";
    public const string NewGameChoose = "new game choose";
    public const string NewGameChooseFolder = "new game choose folder";
    public const string NewGameCreate = "new game create";
    public const string NewGameCancel = "new game cancel";
    public const string NewGameMakes = "new game makes";
    public const string NewGameMakesOne = "new game makes one";
    public const string NewGameMakesEmpty = "new game makes empty";
    public const string NewGameMakesOneEmpty = "new game makes one empty";
    public const string NewGameNeedsLetter = "new game needs letter";
    public const string NewGameNoFolder = "new game no folder";
    public const string NewGameTaken = "new game taken";
    public const string NewGameFailed = "new game failed";

    // depot-render
    public const string RendererFailedBefore = "renderer failed before";
    public const string RendererTimedOut = "renderer timed out";
    public const string RendererLost = "renderer lost";
    public const string RendererSaid = "renderer said";
    public const string RendererCantStart = "renderer cant start";
    public const string RendererUnreadableAnswer = "renderer unreadable answer";
    public const string RendererEmptyAnswer = "renderer empty answer";

    // The Log tab
    public const string LogIgnored = "log ignored";
    public const string LogMissingImage = "log missing image";
    public const string LogMissingString = "log missing string";
    public const string LogUisNote = "log uis note";
    public const string LogRecentFailed = "log recent failed";
}
