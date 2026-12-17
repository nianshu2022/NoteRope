using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ScreenLine
{
    internal sealed class NoteBoxWindow : Window
    {
        readonly StickyNoteCollection notes;
        readonly Action<StickyNote> edit,copy,pin;
        readonly Action<StickyNote[]> rehang;
        readonly TextBox search = new TextBox { Margin=new Thickness(4,8,4,8), Style=NoteUi.TextBoxStyle };
        readonly TextBlock count = new TextBlock { Margin=new Thickness(12,0,4,0), VerticalAlignment=VerticalAlignment.Center, Foreground=NoteUi.Brush("#655E51") };
        readonly TextBlock empty = new TextBlock { HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center,
            Foreground=NoteUi.Brush("#635C50"), FontSize=14, Visibility=Visibility.Collapsed };
        readonly ListBox list = new ListBox { SelectionMode=SelectionMode.Extended, Margin=new Thickness(2,6,2,6),
            Background=Brushes.Transparent, BorderThickness=new Thickness(0), ItemContainerStyle=NoteUi.ListItemStyle, ItemTemplate=NoteUi.NoteRowTemplate };
        readonly Button all, waiting, editButton, copyButton, pinButton, rehangButton, deleteButton;
        bool pendingOnly;
        readonly Button clearSearch;
        readonly TextBlock selectedCount = new TextBlock { VerticalAlignment=VerticalAlignment.Center, FontWeight=FontWeights.SemiBold,
            Foreground=NoteUi.Brush("#465B34"), Margin=new Thickness(12,0,0,0) };
        public NoteBoxWindow(StickyNoteCollection n,Action<string> create,Action paste,Action<StickyNote> e,
            Action<StickyNote> cp,Action<StickyNote> pn,Action<StickyNote[]> rh)
        {
            notes=n; edit=e; copy=cp; pin=pn; rehang=rh;
            NoteUi.Style(this,"便签盒 · NoteRope",640,560);
            MinWidth=460; MinHeight=360;
            var root=new DockPanel { Margin=new Thickness(18,10,18,16) };
            var top=new StackPanel();
            var heading=NoteChrome.Heading(this,"便签盒",NotePaper.Background(2));
            heading.Margin=new Thickness(4,0,-5,2);
            var add=NoteUi.Button("＋ 新建便签",delegate { create(""); },"primary");
            var fromClipboard=NoteUi.Button("粘贴成便签",paste);
            NoteChrome.Interactive(add);
            NoteChrome.Interactive(fromClipboard);
            add.Margin=new Thickness(2,2,16,2);
            DockPanel.SetDock(add,Dock.Right); DockPanel.SetDock(fromClipboard,Dock.Right);
            heading.Children.Add(add); heading.Children.Add(fromClipboard);
            top.Children.Add(heading);
            var searchPanel = new Grid();
            var hint = new TextBlock { Text="搜索便签", IsHitTestVisible=false, VerticalAlignment=VerticalAlignment.Center,
                Foreground=NoteUi.Brush("#6B6457"), Margin=new Thickness(16,0,0,0) };
            System.Windows.Automation.AutomationProperties.SetName(search,"搜索便签");
            search.Padding=new Thickness(12,9,48,9);
            clearSearch=NoteUi.Button("清空",delegate { search.Clear(); search.Focus(); },"quiet");
            clearSearch.Visibility=Visibility.Collapsed;
            clearSearch.HorizontalAlignment=HorizontalAlignment.Right;
            clearSearch.VerticalAlignment=VerticalAlignment.Center;
            clearSearch.Margin=new Thickness(0,0,8,0);
            System.Windows.Automation.AutomationProperties.SetName(clearSearch,"清空搜索");
            searchPanel.Children.Add(search); searchPanel.Children.Add(hint); searchPanel.Children.Add(clearSearch);
            top.Children.Add(searchPanel);
            var filters = new StackPanel { Orientation=Orientation.Horizontal };
            all=NoteUi.Button("全部",delegate { pendingOnly=false; RefreshNotes(); });
            waiting=NoteUi.Button("待挂",delegate { pendingOnly=true; RefreshNotes(); });
            filters.Children.Add(all); filters.Children.Add(waiting); filters.Children.Add(count); filters.Children.Add(selectedCount);
            top.Children.Add(filters); DockPanel.SetDock(top,Dock.Top); root.Children.Add(top);
            var actions=new WrapPanel { Margin=new Thickness(0,10,0,0) };
            actions.Children.Add(editButton=NoteUi.Button("编辑",EditSelected));
            actions.Children.Add(copyButton=NoteUi.Button("复制",CopySelected));
            actions.Children.Add(pinButton=NoteUi.Button("置于桌面",PinSelected));
            actions.Children.Add(rehangButton=NoteUi.Button("挂回绳上",RehangSelected));
            actions.Children.Add(deleteButton=NoteUi.Button("删除所选",DeleteSelected));
            deleteButton.Foreground=NoteUi.Brush("#943F30");
            editButton.ToolTip="编辑选中便签 (Enter)";
            copyButton.ToolTip="复制全文 (Ctrl+C)";
            deleteButton.ToolTip="删除所选便签 (Delete)";
            list.ToolTip="按住 Ctrl 可选多张，按住 Shift 可连续选择";
            ToolTipService.SetInitialShowDelay(list,1600);
            VirtualizingStackPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);
            KeyboardNavigation.SetTabIndex(search,0); KeyboardNavigation.SetTabIndex(list,1);
            DockPanel.SetDock(actions,Dock.Bottom); root.Children.Add(actions);
            ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
            var body=new Grid(); body.Children.Add(list); body.Children.Add(empty); root.Children.Add(body); Content=root;
            search.TextChanged+=delegate { clearSearch.Visibility=search.Text.Length>0 ? Visibility.Visible : Visibility.Collapsed; hint.Visibility=search.Text.Length==0 ? Visibility.Visible : Visibility.Collapsed; RefreshNotes(); };
            list.MouseDoubleClick+=delegate(object sender,MouseButtonEventArgs args) {
                if (args.ChangedButton==MouseButton.Left && ItemsControl.ContainerFromElement(list,args.OriginalSource as DependencyObject)!=null) EditSelected();
            };
            list.SelectionChanged+=delegate { UpdateActions(); };
            Loaded+=delegate { search.Focus(); };
            PreviewKeyDown+=OnKey;
            notes.Changed+=RefreshNotes;
            Closed+=delegate { notes.Changed-=RefreshNotes; };
            RefreshNotes();
        }
        void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key==Key.ImeProcessed || e.Key==Key.System) return;
            if (HandleKey(e.Key,Keyboard.Modifiers)) e.Handled=true;
        }
        internal bool HandleKey(Key key, ModifierKeys modifiers)
        {
            if (modifiers==ModifierKeys.Control && key==Key.F) { search.Focus(); search.SelectAll(); return true; }
            if (modifiers==ModifierKeys.None && key==Key.Escape && search.Text.Length>0) { search.Clear(); search.Focus(); return true; }
            if (search.IsKeyboardFocusWithin && modifiers==ModifierKeys.None && key==Key.Down && list.Items.Count>0)
            {
                list.SelectedIndex=0; list.ScrollIntoView(list.SelectedItem); list.UpdateLayout();
                var row=list.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
                if(row!=null) row.Focus();
                return true;
            }
            if(!list.IsKeyboardFocusWithin) return false;
            if(modifiers==ModifierKeys.None && key==Key.Enter && editButton.IsEnabled) { EditSelected(); return true; }
            if(modifiers==ModifierKeys.None && key==Key.Delete && deleteButton.IsEnabled) { DeleteSelected(); return true; }
            if(modifiers==ModifierKeys.Control && key==Key.C && copyButton.IsEnabled) { CopySelected(); return true; }
            return false;
        }
        void UpdateActions()
        {
            bool single=list.SelectedItems.Count==1 && Selected!=null;
            editButton.IsEnabled=copyButton.IsEnabled=single;
            selectedCount.Text=list.SelectedItems.Count==0?"":"已选 "+list.SelectedItems.Count+" 条";
            pinButton.IsEnabled=single && Selected.Placement!=NotePlacement.Desktop;
            rehangButton.IsEnabled=list.SelectedItems.Cast<StickyNote>().Any(n=>n.Placement!=NotePlacement.Rope);
            deleteButton.IsEnabled=list.SelectedItems.Count>0;
        }
        public void RefreshNotes()
        {
            string q=search.Text.Trim();
            var selected=new HashSet<string>(list.SelectedItems.Cast<StickyNote>().Select(x=>x.Id));
            var filtered=notes.Items.Where(x=>(!pendingOnly || x.Placement!=NotePlacement.Rope) &&
                x.Content.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0).OrderByDescending(x=>x.ModifiedUtc).ToList();
            list.ItemsSource=filtered;
            all.Tag=pendingOnly?"quiet":"selected"; waiting.Tag=pendingOnly?"selected":"quiet";
            count.Text=(q.Length==0?"共 ":"找到 ")+filtered.Count+" 条";
            empty.Text=q.Length>0?"没有找到匹配的便签":pendingOnly?"没有待挂便签":"还没有便签，点击“新建便签”开始记录";
            empty.Visibility=filtered.Count==0?Visibility.Visible:Visibility.Collapsed;
            foreach(var n in filtered) if(selected.Contains(n.Id) && !list.SelectedItems.Contains(n)) list.SelectedItems.Add(n);
            if (Selected!=null && list.SelectedItems.Count==1) list.ScrollIntoView(Selected);
            UpdateActions();
        }
        internal IEnumerable<StickyNote> RemovedRows(HashSet<string> remaining)
        {
            return list.Items.Cast<StickyNote>().Where(n=>!remaining.Contains(n.Id)).ToArray();
        }
        internal FrameworkElement Row(StickyNote note)
        {
            if (WindowState==WindowState.Minimized) return null;
            var row=list.ItemContainerGenerator.ContainerFromItem(note) as FrameworkElement;
            if (row==null || !row.IsVisible) return null;
            double top=row.TranslatePoint(new Point(),list).Y;
            return top>=-1 && top+row.ActualHeight<=list.ActualHeight+1 ? row : null;
        }
        StickyNote Selected { get { return list.SelectedItem as StickyNote; } }
        void EditSelected() { if(Selected!=null) edit(Selected); }
        void CopySelected() { if(Selected!=null) copy(Selected); }
        void PinSelected() { if(Selected!=null) pin(Selected); }
        void RehangSelected() { rehang(list.SelectedItems.Cast<StickyNote>().Where(n=>n.Placement!=NotePlacement.Rope).ToArray()); }
        void DeleteSelected() { NoteUi.Delete(this, notes, list.SelectedItems.Cast<StickyNote>().ToArray()); }
    }
}
