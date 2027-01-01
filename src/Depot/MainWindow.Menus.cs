using Avalonia.Controls;
using Avalonia.Input;
using Depot.Designer;
using Depot.Documents;
using Depot.Menus;
using Depot.Rendering;

namespace Depot;

/// <summary>The window's menus, and the shorter ones its buttons open.</summary>
public sealed partial class MainWindow
{
    /// <summary>Depot's menus, shown in the desktop's global menu bar where it has one, and behind ☰ where it doesn't.</summary>
    public IReadOnlyList<AppMenuGroup> Menus { get; }

    /// <summary>Where Hudini's guide to UIScript is, which Help opens.</summary>
    public static readonly Uri GuideAddress = new("https://github.com/tonytins/Hudini/blob/main/docs/uiscript/UIX.md");

    private List<MenuEntry> AppearanceEntries() =>
    [
        // A game says what its documents are read with, so it's changed there.
        new MenuCommand(Words.Get(TextKeys.ItemChooseAppearance), () => _ = ChooseAppearanceAsync(), IsEnabled: () => Game is null),
        new MenuCommand(Words.Get(TextKeys.ItemNoAppearance), () => UseAppearance(null), IsEnabled: () => AppearancePath is not null && Game is null),
    ];

    private void ShowAppearanceChoices()
    {
        if (Game is null)
            ShowFlyout([.. AppearanceEntries(), new MenuSeparator(), .. LookEntries()], appearanceButton, PlacementMode.BottomEdgeAlignedRight);
        else
            _ = ChangeGameAsync();
    }

    private MenuCommand[] NewEntries() =>
    [
        new MenuCommand(Words.Get(TextKeys.ItemNewWindow), () => New(BlankDocument.Window), new KeyGesture(Key.N, KeyModifiers.Control)),
        new MenuCommand(Words.Get(TextKeys.ItemNewPanel), () => New(BlankDocument.Panel), new KeyGesture(Key.N, KeyModifiers.Control | KeyModifiers.Shift)),
        new MenuCommand(Words.Get(TextKeys.ItemNewDrawer), () => New(BlankDocument.Drawer)),
        new MenuCommand(Words.Get(TextKeys.ItemNewShell), () => New(BlankDocument.Shell)),
        new MenuCommand(Words.Get(TextKeys.ItemNewScene), () => New(BlankDocument.Scene)),
    ];

    // It has to be in a game for another script to use it.
    private MenuCommand NewScriptEntry() => new(Words.Get(TextKeys.ItemNewScript), () => _ = ChooseAndAddScriptAsync(), IsEnabled: () => Game is not null);

    private MenuCommand[] LookEntries() =>
        [.. Enum.GetValues<CanvasLook>().Select(look => new MenuCommand(look.Title(), () => Look = look, IsEnabled: () => Game is null, IsChecked: () => Look == look))];

    private MenuCommand[] ZoomEntries() =>
    [
        new MenuCommand(Words.Get(TextKeys.ZoomFit), () => ChosenZoom = null, IsChecked: () => ChosenZoom is null),
        .. Zooms.Select(zoom => new MenuCommand(Words.Get(TextKeys.ZoomPercent, $"{zoom * 100:0}"), () => ChosenZoom = zoom, IsChecked: () => ChosenZoom == zoom)),
    ];

    private MenuCommand[] BackdropEntries() =>
    [
        new MenuCommand(Words.Get(TextKeys.BackdropDark), () => IsBackdropLight = false, IsEnabled: () => HasBackdrop, IsChecked: () => !IsBackdropLight),
        new MenuCommand(Words.Get(TextKeys.BackdropLight), () => IsBackdropLight = true, IsEnabled: () => HasBackdrop, IsChecked: () => IsBackdropLight),
    ];

    private List<AppMenuGroup> BuildMenus()
    {
        bool Writable() => Document is { IsReadOnly: false };
        bool Editable() => Design is { IsEditable: true };
        // Menus are filled as the text changes, before a selection the text no longer has is let go of.
        bool Selected() => Editable() && Selection < Design!.Xml!.Children.Count;
        bool HasHolder() => Selected() && DesignEdits.HolderBeside(Design!, Selection!.Value) is not null;
        bool IsHeld() => Selected() && DesignEdits.CanMoveOut(Design!, Selection!.Value);
        KeyGesture Ctrl(Key key, KeyModifiers more = KeyModifiers.None) => new(key, KeyModifiers.Control | more);

        return
        [
            new(Words.Get(TextKeys.MenuFile),
            [
                new MenuCommand(Words.Get(TextKeys.ItemNewGame), () => _ = NewGameAsync()),
                .. NewEntries(),
                NewScriptEntry(),
                new MenuCommand(Words.Get(TextKeys.ItemOpen), () => _ = ChooseAndOpenAsync(), Ctrl(Key.O)),
                new MenuCommand(Words.Get(TextKeys.ItemOpenScene), () => OpenScene(), Ctrl(Key.O, KeyModifiers.Shift), () => PlacedScene is not null),
                new MenuCommand(Words.Get(TextKeys.ItemOpenItsGame), () => _ = OpenItsGameAsync(), IsEnabled: () => ItsGame is not null),
                new MenuSeparator(),
                new MenuCommand(Words.Get(TextKeys.ItemSave), SaveOrAsk, Ctrl(Key.S), () => HasUnsavedChanges),
                new MenuCommand(Words.Get(TextKeys.ItemSaveAs), () => _ = ChooseAndSaveAsAsync(), Ctrl(Key.S, KeyModifiers.Shift), Writable),
                new MenuCommand(Words.Get(TextKeys.ItemSaveAll), () => SaveAll(), Ctrl(Key.S, KeyModifiers.Alt), () => tabs.Exists(each => each is { HasUnsavedChanges: true, IsUntitled: false })),
                new MenuSeparator(),
                new MenuCommand(Words.Get(TextKeys.ItemCloseTab), () => _ = CloseShownAsync(), Ctrl(Key.W), () => tabs.Count > 0),
                new MenuCommand(Words.Get(TextKeys.ItemCloseWindow), Close, Ctrl(Key.W, KeyModifiers.Shift)),
                new MenuCommand(Words.Get(TextKeys.ItemQuit), Close, Ctrl(Key.Q)),
            ]),
            new(Words.Get(TextKeys.MenuEdit),
            [
                new MenuCommand(Words.Get(TextKeys.ItemUndo), Undo, Ctrl(Key.Z), () => CanUndo),
                new MenuCommand(Words.Get(TextKeys.ItemRedo), Redo, Ctrl(Key.Z, KeyModifiers.Shift), () => CanRedo),
                new MenuSeparator(),
                new MenuCommand(Words.Get(TextKeys.ItemDuplicate), () => DuplicateSelection(), Ctrl(Key.D), Selected),
                new MenuCommand(Words.Get(TextKeys.ItemDelete), () => DeleteSelection(), new KeyGesture(Key.Delete), Selected),
            ]),
            new(Words.Get(TextKeys.MenuInsert),
            [
                .. DesignEdits.Library.Select(control => new MenuCommand(control.Element, () => Add(control.Element), IsEnabled: Editable)),
                new MenuSeparator(),
                .. DesignEdits.Layout.Select(item => new MenuCommand(item.Element, () => Add(item.Element), IsEnabled: Editable)),
                new MenuSeparator(),
                .. DesignEdits.Parts.Select(part => new MenuCommand(part.Title, () => Add(part.Element), IsEnabled: Editable)),
                new MenuSeparator(),
                new AppMenuGroup(Words.Get(TextKeys.ItemScene), SceneEntries),
            ]),
            new(Words.Get(TextKeys.MenuArrange),
            [
                new MenuCommand(Words.Get(TextKeys.ItemBringForward), () => BringForward(), Ctrl(Key.OemCloseBrackets), Selected),
                new MenuCommand(Words.Get(TextKeys.ItemSendBackward), () => SendBackward(), Ctrl(Key.OemOpenBrackets), Selected),
                new MenuSeparator(),
                new MenuCommand(Words.Get(TextKeys.ItemMoveIn), () => MoveIn(), Ctrl(Key.OemCloseBrackets, KeyModifiers.Shift), HasHolder),
                new MenuCommand(Words.Get(TextKeys.ItemMoveOut), () => MoveOut(), Ctrl(Key.OemOpenBrackets, KeyModifiers.Shift), IsHeld),
            ]),
            new(Words.Get(TextKeys.MenuView),
            [
                new AppMenuGroup(Words.Get(TextKeys.ItemLook), LookEntries()),
                new AppMenuGroup(Words.Get(TextKeys.ItemAppearance), AppearanceEntries()),
                new MenuSeparator(),
                new AppMenuGroup(Words.Get(TextKeys.ItemZoom), ZoomEntries()),
                new AppMenuGroup(Words.Get(TextKeys.ItemBackdrop), BackdropEntries()),
                new MenuSeparator(),
                new MenuCommand(Words.Get(TextKeys.ItemShowText), () => Toggle(BottomPane.Text), IsEnabled: () => !tab.IsScriptAlone, IsChecked: () => ShownPane == BottomPane.Text),
                new MenuCommand(Words.Get(TextKeys.ItemShowScript), () => Toggle(BottomPane.Script), IsEnabled: () => Game is not null, IsChecked: () => ShownPane == BottomPane.Script),
                new MenuCommand(Words.Get(TextKeys.ItemShowLog), () => Toggle(BottomPane.Log), IsChecked: () => ShownPane == BottomPane.Log),
                new MenuCommand(Words.Get(TextKeys.ItemExpandPane), () => IsPaneExpanded = !IsPaneExpanded, Ctrl(Key.E, KeyModifiers.Shift), () => !tab.IsScriptAlone, IsChecked: () => IsPaneExpanded),
                new MenuSeparator(),
                new MenuCommand(Words.Get(TextKeys.ItemNextTab), () => GoToNext(1), Ctrl(Key.Tab), () => tabs.Count > 1),
                new MenuCommand(Words.Get(TextKeys.ItemPreviousTab), () => GoToNext(-1), Ctrl(Key.Tab, KeyModifiers.Shift), () => tabs.Count > 1),
            ]),
            new(Words.Get(TextKeys.MenuGame),
            [
                new MenuCommand(Words.Get(TextKeys.ItemPlay), () => Play(), new KeyGesture(Key.F5), () => Game is not null && !IsPlaying),
                new MenuCommand(Words.Get(TextKeys.ItemStop), StopPlaying, new KeyGesture(Key.F5, KeyModifiers.Shift), () => IsPlaying),
                new MenuSeparator(),
                new MenuCommand(Words.Get(TextKeys.ItemAddPictures), () => _ = ChooseAndAddPicturesAsync(), IsEnabled: () => Game is not null),
                new MenuCommand(Words.Get(TextKeys.ItemGameSettings), () => _ = ChangeGameAsync(), IsEnabled: () => Game is not null),
                new MenuCommand(Words.Get(TextKeys.ItemOpenFolder), () => _ = OpenFolderAsync(), IsEnabled: () => Game is not null),
            ]),
            new(Words.Get(TextKeys.MenuHelp),
            [
                new MenuCommand(Words.Get(TextKeys.ItemGuide), () => _ = OpenGuideAsync()),
            ]),
        ];
    }

    /// <summary>Shows menu entries as they are now, under <paramref name="target"/>.</summary>
    private static void ShowFlyout(IEnumerable<MenuEntry> entries, Control target, PlacementMode placement)
    {
        var flyout = AppMenu.Flyout(entries);
        flyout.Placement = placement;
        flyout.ShowAt(target);
    }

    // The global menu bar holds a copy of the menus, so it's filled again whenever what's enabled or checked changes.
    // Menus is null only while the constructor builds it.
    private void RefreshMenus()
    {
        if (Menus is not null)
            AppMenu.Fill(nativeMenu, Menus);
    }

    private async Task OpenGuideAsync()
    {
        if (!await Launcher.LaunchUriAsync(GuideAddress))
            ShowStatus(Words.Get(TextKeys.StatusGuideFailed, GuideAddress), isProblem: true);
    }
}
