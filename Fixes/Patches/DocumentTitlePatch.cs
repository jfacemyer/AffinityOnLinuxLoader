using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using HarmonyLib;
using AolLoader.Core;

namespace AolFixes.Patches
{
    /// <summary>
    /// Show the current document's name in the empty part of the menu bar.
    ///
    /// Affinity draws its own title bar: the window's title is only ever "Affinity", and
    /// the only place a document's name shows is its tab, which a single document in a
    /// full-screen window does not always make obvious. The menu bar is the
    /// PART_WindowTitleBar part of the AffinityWindow template, a grid whose second column
    /// holds the menu, left-aligned, and fills the width up to the window buttons; the
    /// name goes in the space the menu leaves there. It does not take the mouse, so that
    /// space still moves and maximizes the window.
    ///
    /// DocumentViewService.OnCurrentViewChanged runs whenever the active document changes,
    /// to another document or to none; the document's own PropertyChanged covers a rename
    /// by Save As.
    /// </summary>
    public static class DocumentTitlePatch
    {
        private const double Gap = 24;

        private static PropertyInfo _currentDocument;
        private static PropertyInfo _title;
        private static object _service;
        private static object _watched;
        private static Delegate _titleHandler;
        private static TextBlock _label;
        private static FrameworkElement _menu;

        public static void ApplyPatches(Harmony harmony)
        {
            var serifAssembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "Serif.Affinity");
            var serviceType = serifAssembly?.GetType("Serif.Affinity.Services.DocumentViewService");
            var changed = serviceType?.GetMethod("OnCurrentViewChanged",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _currentDocument = serviceType?.GetProperty("CurrentDocument");
            if (changed == null || _currentDocument == null)
            {
                Logger.Error("DocumentViewService.OnCurrentViewChanged not found; no document title in the menu bar");
                return;
            }
            harmony.Patch(changed, postfix: new HarmonyMethod(typeof(DocumentTitlePatch),
                nameof(OnCurrentViewChanged_Postfix)));
            Logger.Info("Patched DocumentViewService.OnCurrentViewChanged (document title in the menu bar)");
        }

        public static void OnCurrentViewChanged_Postfix(object __instance)
        {
            _service = __instance;
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null)
                return;
            if (dispatcher.CheckAccess())
                Refresh();
            else
                dispatcher.BeginInvoke(new Action(Refresh));
        }

        private static void Refresh()
        {
            try
            {
                var document = _service == null ? null : _currentDocument.GetValue(_service);
                Watch(document);
                var label = Label();
                if (label == null)
                    return;
                string title = null;
                if (document != null)
                {
                    _title = _title ?? document.GetType().GetProperty("Title");
                    title = _title?.GetValue(document) as string;
                }
                label.Text = title ?? "";
                label.Visibility = string.IsNullOrEmpty(title) ? Visibility.Collapsed : Visibility.Visible;
            }
            catch (Exception e)
            {
                Logger.Error("Document title in the menu bar: " + e.Message);
            }
        }

        private static void Watch(object document)
        {
            if (ReferenceEquals(document, _watched))
                return;
            if (_watched != null)
            {
                if (_watched is INotifyPropertyChanged old)
                    old.PropertyChanged -= Document_PropertyChanged;
                TitleChanged(_watched, false);
            }
            _watched = document;
            if (_watched != null)
            {
                if (_watched is INotifyPropertyChanged now)
                    now.PropertyChanged += Document_PropertyChanged;
                TitleChanged(_watched, true);
            }
        }

        /// <summary>Document.TitleChanged, whatever its handler type: a Save As renames.</summary>
        private static void TitleChanged(object document, bool add)
        {
            try
            {
                var ev = document.GetType().GetEvent("TitleChanged");
                if (ev == null)
                    return;
                _titleHandler = _titleHandler ?? Delegate.CreateDelegate(ev.EventHandlerType,
                    typeof(DocumentTitlePatch).GetMethod(nameof(Document_TitleChanged),
                        BindingFlags.NonPublic | BindingFlags.Static), false);
                if (_titleHandler == null)
                    return;
                if (add)
                    ev.AddEventHandler(document, _titleHandler);
                else
                    ev.RemoveEventHandler(document, _titleHandler);
            }
            catch (Exception e)
            {
                Logger.Debug("Document.TitleChanged not watched: " + e.Message);
            }
        }

        private static void Document_TitleChanged(object sender, EventArgs e)
        {
            Application.Current?.Dispatcher?.BeginInvoke(new Action(Refresh));
        }

        private static void Document_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != "Title" && e.PropertyName != "Path")
                return;
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null)
                return;
            dispatcher.BeginInvoke(new Action(Refresh));
        }

        /// <summary>The label in the main window's menu bar, made the first time it is needed,
        /// and again if the window's template has been applied anew since.</summary>
        private static TextBlock Label()
        {
            if (_label != null && PresentationSource.FromVisual(_label) != null)
                return _label;

            var window = Application.Current?.MainWindow;
            if (window == null || window.Template == null)
                return null;
            var titleBar = window.Template.FindName("PART_WindowTitleBar", window) as DependencyObject;
            var grid = titleBar == null ? null : FindGrid(titleBar);
            if (grid == null)
            {
                Logger.Warning("Menu bar not found; no document title shown");
                return null;
            }
            _menu = grid.Children.OfType<FrameworkElement>()
                .FirstOrDefault(c => Grid.GetColumn(c) == 1 && Grid.GetRow(c) == 0);

            _label = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                IsHitTestVisible = false,
                Focusable = false,
                Opacity = 0.75,
            };
            if (_menu != null)
            {
                _label.SetBinding(TextBlock.ForegroundProperty,
                    new System.Windows.Data.Binding { Source = _menu, Path = new PropertyPath(TextElement.ForegroundProperty) });
                _label.SetBinding(TextBlock.FontSizeProperty,
                    new System.Windows.Data.Binding { Source = _menu, Path = new PropertyPath(TextElement.FontSizeProperty) });
                _menu.SizeChanged += (s, e) => Place();
            }
            Grid.SetColumn(_label, 1);
            Grid.SetRow(_label, 0);
            grid.Children.Add(_label);
            Place();
            Logger.Info("Document title added to the menu bar");
            return _label;
        }

        /// <summary>Keep the label clear of the menu: centered in what the menu leaves.</summary>
        private static void Place()
        {
            if (_label == null)
                return;
            double left = (_menu?.ActualWidth ?? 0) + (_menu?.Margin.Left ?? 0) + Gap;
            _label.Margin = new Thickness(left, 0, Gap, 0);
        }

        /// <summary>The grid laid out inside the title bar part: the part itself, its content,
        /// or the first grid below it.</summary>
        private static Grid FindGrid(DependencyObject root)
        {
            // The menu bar's grid: system menu, menu, loading text, three window buttons.
            if (root is Grid g && g.ColumnDefinitions.Count >= 3)
                return g;
            if (root is ContentControl cc && cc.Content is DependencyObject content)
            {
                var inContent = FindGrid(content);
                if (inContent != null)
                    return inContent;
            }
            if (root is FrameworkElement fe)
                fe.ApplyTemplate();
            int n = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < n; i++)
            {
                var found = FindGrid(VisualTreeHelper.GetChild(root, i));
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
