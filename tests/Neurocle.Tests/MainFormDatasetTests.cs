using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Neurocle.Application.Projects;
using Neurocle.Infrastructure.Persistence;
using Neurocle.WinForms;
using Neurocle.WinForms.Resources;

namespace Neurocle.Tests
{
    [TestClass]
    public class MainFormDatasetTests
    {
        [STATestMethod]
        public void Manual_dataset_buttons_update_both_lists_without_reselecting()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string firstPath = Path.Combine(directory, "first.png");
                string secondPath = Path.Combine(directory, "second.png");
                CreateSolidImage(firstPath, Color.Red);
                CreateSolidImage(secondPath, Color.Blue);
                using (var store = ProjectStore.Create(Path.Combine(directory, "project.neurocle")))
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    ProjectImage[] images = store.ImportFiles(new[] { firstPath, secondPath }).ToArray();
                    AnnotationSet set = store.CreateAnnotationSet("inspection", AnnotationSetType.Cla);
                    string classId = store.GetClasses(set.Id).Single().Id;
                    store.SetClaClass(set.Id, images[0].Id, classId);
                    store.SetRetest(set.Id, new[] { images[0].Id }, true);
                    store.SetDatasetAssignments(set.Id, new[] { images[1].Id }, DatasetAssignmentStatus.Test);

                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    Field<TabControl>(form, "pages").SelectedTab = Field<TabPage>(form, "datasetPage");
                    System.Windows.Forms.Application.DoEvents();
                    ListView assignments = Field<ListView>(form.DatasetAssignments, "list");
                    ListView browser = Field<ListView>(form.ImageBrowser, "list");
                    Field<ComboBox>(form.DatasetAssignments, "classFilter").SelectedItem = "class1";
                    assignments.SelectedIndices.Add(0);
                    var actions = new[]
                    {
                        new { Button = "trainButton", Status = DatasetAssignmentStatus.Train, Text = Strings.DatasetTrain },
                        new { Button = "testButton", Status = DatasetAssignmentStatus.Test, Text = Strings.DatasetTest },
                        new { Button = "unassignedButton", Status = DatasetAssignmentStatus.Unassigned, Text = Strings.DatasetUnassigned },
                        new { Button = "notUsedButton", Status = DatasetAssignmentStatus.NotUsed, Text = Strings.DatasetNotUsed }
                    };
                    foreach (var action in actions)
                    {
                        Field<Button>(form.DatasetAssignments, action.Button).PerformClick();

                        Assert.IsTrue(assignments.Items[0].SubItems.Cast<ListViewItem.ListViewSubItem>().Any(value => value.Text == action.Text));
                        Assert.IsTrue(browser.Items[0].SubItems.Cast<ListViewItem.ListViewSubItem>().Any(value => value.Text == action.Text), action.Button);
                        CollectionAssert.AreEqual(new[] { images[0].Id }, form.DatasetAssignments.SelectedImageIds.ToArray());
                        Assert.AreEqual(classId, store.GetClaClassId(set.Id, images[0].Id));
                        DatasetAssignment[] snapshot = store.GetDatasetAssignments(set.Id).ToArray();
                        Assert.AreEqual(action.Status, snapshot.Single(row => row.ImageId == images[0].Id).Status);
                        Assert.IsTrue(snapshot.Single(row => row.ImageId == images[0].Id).Retest);
                        Assert.AreEqual(DatasetAssignmentStatus.Test, snapshot.Single(row => row.ImageId == images[1].Id).Status);
                    }
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        [DataRow(1, true)]
        [DataRow(2, true)]
        [DataRow(2, false)]
        public void Clear_dataset_from_the_right_click_menu_updates_only_confirmed_images(int count, bool confirm)
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            Point originalCursor = Cursor.Position;
            try
            {
                string[] paths = new[] { "first.png", "second.png", "third.png" }
                    .Select(name => Path.Combine(directory, name)).ToArray();
                CreateSolidImage(paths[0], Color.Red);
                CreateSolidImage(paths[1], Color.Blue);
                CreateSolidImage(paths[2], Color.Green);
                using (var store = ProjectStore.Create(Path.Combine(directory, "project.neurocle")))
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    ProjectImage[] images = store.ImportFiles(paths).ToArray();
                    AnnotationSet set = store.CreateAnnotationSet("inspection", AnnotationSetType.Obd);
                    string[] ids = images.Select(image => image.Id).ToArray();
                    store.SetDatasetAssignments(set.Id, ids, DatasetAssignmentStatus.Train);
                    store.SetRetest(set.Id, ids, true);
                    store.AddObdAnnotation(set.Id, ids[0], store.GetClasses(set.Id).Single().Id, 1, 1, 3, 3);
                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    Field<TabControl>(form, "pages").SelectedTab = Field<TabPage>(form, "annotationPage");
                    System.Windows.Forms.Application.DoEvents();
                    ListView browser = Field<ListView>(form.ImageBrowser, "list");
                    browser.SelectedIndices.Clear();
                    for (int index = 0; index < count; index++) browser.SelectedIndices.Add(index);
                    string imagePath = Path.Combine(store.ImagesDirectory, images[0].ManagedFileName);
                    DateTime deadline = DateTime.UtcNow.AddSeconds(5);
                    while (form.AnnotationCanvas.LoadedImagePath != imagePath && DateTime.UtcNow < deadline)
                    {
                        System.Windows.Forms.Application.DoEvents();
                        Thread.Sleep(10);
                    }
                    Assert.AreEqual(imagePath, form.AnnotationCanvas.LoadedImagePath);
                    string annotationId = form.AnnotationCanvas.ObdAnnotations.Single().Id;

                    var item = OpenClearMenuItem(browser, Strings.DatasetClearSet, count);
                    (string Caption, string Text) prompt = AnswerNativeConfirmation(item, confirm);
                    Assert.AreEqual(Strings.DatasetClearSet, prompt.Caption);
                    StringAssert.Contains(prompt.Text, "清除資料集");
                    StringAssert.Contains(prompt.Text, $"標註集：{set.Name}");
                    StringAssert.Contains(prompt.Text, $"圖片數量：{count}");
                    CollectionAssert.AreEqual(ids.Take(count).ToArray(), form.ImageBrowser.SelectedImageIds.ToArray());
                    Assert.AreEqual(imagePath, form.AnnotationCanvas.LoadedImagePath);
                    Assert.AreEqual(annotationId, form.AnnotationCanvas.ObdAnnotations.Single().Id);
                    ListView assignments = Field<ListView>(form.DatasetAssignments, "list");
                    for (int index = 0; index < ids.Length; index++)
                    {
                        bool cleared = confirm && index < count;
                        string expected = cleared ? Strings.DatasetUnassigned : Strings.DatasetTrain;
                        Assert.IsTrue(browser.Items[index].SubItems.Cast<ListViewItem.ListViewSubItem>().Any(cell => cell.Text == expected));
                        Assert.IsTrue(assignments.Items[index].SubItems.Cast<ListViewItem.ListViewSubItem>().Any(cell => cell.Text == expected));
                        DatasetAssignment row = store.GetDatasetAssignments(set.Id).Single(value => value.ImageId == ids[index]);
                        Assert.AreEqual(cleared ? DatasetAssignmentStatus.Unassigned : DatasetAssignmentStatus.Train, row.Status);
                        Assert.IsTrue(row.Retest);
                    }
                }
            }
            finally
            {
                Cursor.Position = originalCursor;
                Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        [DataRow(1, true)]
        [DataRow(2, true)]
        [DataRow(2, false)]
        public void Retest_button_and_right_click_clear_update_both_lists_without_reselecting(int count, bool confirm)
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            Point originalCursor = Cursor.Position;
            try
            {
                string[] paths = new[] { "first.png", "second.png", "third.png" }
                    .Select(name => Path.Combine(directory, name)).ToArray();
                CreateSolidImage(paths[0], Color.Red);
                CreateSolidImage(paths[1], Color.Blue);
                CreateSolidImage(paths[2], Color.Green);
                using (var store = ProjectStore.Create(Path.Combine(directory, "project.neurocle")))
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    string[] ids = store.ImportFiles(paths).Select(image => image.Id).ToArray();
                    AnnotationSet set = store.CreateAnnotationSet("inspection", AnnotationSetType.Cla);
                    string classId = store.GetClasses(set.Id).Single().Id;
                    store.SetClaClass(set.Id, ids[0], classId);
                    store.SetDatasetAssignments(set.Id, new[] { ids[0] }, DatasetAssignmentStatus.Train);
                    store.SetDatasetAssignments(set.Id, new[] { ids[1], ids[2] }, DatasetAssignmentStatus.Test);
                    store.SetRetest(set.Id, new[] { ids[2] }, true);
                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    Field<TabControl>(form, "pages").SelectedTab = Field<TabPage>(form, "datasetPage");
                    System.Windows.Forms.Application.DoEvents();
                    ListView browser = Field<ListView>(form.ImageBrowser, "list");
                    ListView assignments = Field<ListView>(form.DatasetAssignments, "list");
                    browser.SelectedIndices.Clear();
                    for (int index = 0; index < count; index++)
                    {
                        browser.SelectedIndices.Add(index);
                        assignments.SelectedIndices.Add(index);
                    }

                    Field<Button>(form.DatasetAssignments, "retestButton").PerformClick();
                    AssertRetestRows(browser, assignments, store, set, ids, count);

                    var item = OpenClearMenuItem(assignments, Strings.DatasetClearRetest, count);
                    (string Caption, string Text) prompt = AnswerNativeConfirmation(item, confirm);
                    Assert.AreEqual(Strings.DatasetClearRetest, prompt.Caption);
                    AssertRetestRows(browser, assignments, store, set, ids, confirm ? 0 : count);
                    Assert.AreEqual(classId, store.GetClaClassId(set.Id, ids[0]));
                    CollectionAssert.AreEqual(ids.Take(count).ToArray(), form.ImageBrowser.SelectedImageIds.ToArray());
                    CollectionAssert.AreEqual(ids.Take(count).ToArray(), form.DatasetAssignments.SelectedImageIds.ToArray());
                }
            }
            finally
            {
                Cursor.Position = originalCursor;
                Directory.Delete(directory, true);
            }
        }

        private static void AssertRetestRows(ListView browser, ListView assignments, ProjectStore store, AnnotationSet set, string[] ids, int retestPrefixCount)
        {
            var rows = store.GetDatasetAssignments(set.Id).ToDictionary(row => row.ImageId, StringComparer.Ordinal);
            for (int index = 0; index < ids.Length; index++)
            {
                bool retest = index < retestPrefixCount || index == ids.Length - 1;
                string expected = retest ? Strings.DatasetFilterRetest : Strings.DatasetFilterNoRetest;
                Assert.AreEqual(expected, browser.Items[index].SubItems[4].Text);
                Assert.AreEqual(expected, assignments.Items[index].SubItems[5].Text);
                Assert.AreEqual(retest, rows[ids[index]].Retest);
                Assert.AreEqual(index == 0 ? DatasetAssignmentStatus.Train : DatasetAssignmentStatus.Test, rows[ids[index]].Status);
            }
        }

        [STATestMethod]
        public void Dataset_page_uses_one_searchable_list_for_selection_and_actions()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            Point originalCursor = Cursor.Position;
            try
            {
                string[] paths = new[] { "batch-one.png", "batch-two.png", "elsewhere.png" }
                    .Select(name => Path.Combine(directory, name)).ToArray();
                CreateSolidImage(paths[0], Color.Red);
                CreateSolidImage(paths[1], Color.Blue);
                CreateSolidImage(paths[2], Color.Green);
                using (var store = ProjectStore.Create(Path.Combine(directory, "project.neurocle")))
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    string[] ids = store.ImportFiles(paths).Select(image => image.Id).ToArray();
                    AnnotationSet set = store.CreateAnnotationSet("inspection", AnnotationSetType.Cla);
                    string classId = store.GetClasses(set.Id).Single().Id;
                    store.SetClaClass(set.Id, ids[0], classId);
                    store.SetClaClass(set.Id, ids[1], classId);
                    AnnotationClass excluded = store.AddClass(set.Id, "other", "#123456");
                    store.SetClaClass(set.Id, ids[2], excluded.Id);
                    store.SetDatasetAssignments(set.Id, ids.Take(2).ToArray(), DatasetAssignmentStatus.Train);
                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    form.ImageBrowser.SelectImages(new[] { ids[2] });
                    TabControl pages = Field<TabControl>(form, "pages");
                    int imageCanvasLeft = form.ImageCanvas.PointToScreen(Point.Empty).X;
                    pages.SelectedTab = Field<TabPage>(form, "datasetPage");
                    System.Windows.Forms.Application.DoEvents();
                    Assert.IsFalse(form.ImageBrowser.Visible);
                    ListView list = Field<ListView>(form.DatasetAssignments, "list");
                    Assert.IsTrue(list.PointToScreen(Point.Empty).X < imageCanvasLeft);
                    TextBox search = form.DatasetAssignments.Controls.Find("fileNameSearch", true).OfType<TextBox>().Single();
                    search.Text = " BATCH ";
                    Assert.AreEqual(2, list.VirtualListSize);
                    Field<ComboBox>(form.DatasetAssignments, "setFilter").SelectedItem = Strings.DatasetTest;
                    Assert.AreEqual(0, list.VirtualListSize);
                    Field<ComboBox>(form.DatasetAssignments, "setFilter").SelectedItem = Strings.DatasetFilterAll;
                    ComboBox classFilter = Field<ComboBox>(form.DatasetAssignments, "classFilter");
                    classFilter.SelectedItem = excluded.Name;
                    Assert.AreEqual(0, list.VirtualListSize);
                    classFilter.SelectedItem = "class1";
                    ComboBox annotationFilter = Field<ComboBox>(form.DatasetAssignments, "annotationFilter");
                    annotationFilter.SelectedItem = Strings.DatasetFilterEmpty;
                    Assert.AreEqual(0, list.VirtualListSize);
                    annotationFilter.SelectedItem = Strings.DatasetFilterAnnotated;
                    Field<ComboBox>(form.DatasetAssignments, "retestFilter").SelectedItem = Strings.DatasetFilterRetest;
                    Assert.AreEqual(0, list.VirtualListSize);
                    Field<ComboBox>(form.DatasetAssignments, "retestFilter").SelectedItem = Strings.DatasetFilterAll;
                    Assert.AreEqual(2, list.VirtualListSize);

                    list.SelectedIndices.Add(0);
                    list.SelectedIndices.Add(1);
                    CollectionAssert.AreEqual(ids.Take(2).ToArray(), form.DatasetAssignments.SelectedImageIds.ToArray());
                    OpenClearMenuItem(list, Strings.DatasetClearSet, 2);
                    CollectionAssert.AreEqual(
                        new[] { $"{Strings.DatasetClearRetest} (2)", $"{Strings.DatasetClearClass} (2)", $"{Strings.DatasetClearSet} (2)" },
                        list.ContextMenuStrip.Items.Cast<ToolStripItem>().Select(item => item.Text).ToArray());
                    list.ContextMenuStrip.Close();
                    Field<Button>(form.DatasetAssignments, "testButton").PerformClick();
                    Field<Button>(form.DatasetAssignments, "retestButton").PerformClick();
                    var assignments = store.GetDatasetAssignments(set.Id).ToDictionary(row => row.ImageId, StringComparer.Ordinal);
                    foreach (string id in ids.Take(2))
                    {
                        Assert.AreEqual(DatasetAssignmentStatus.Test, assignments[id].Status);
                        Assert.IsTrue(assignments[id].Retest);
                    }
                    Assert.AreEqual(DatasetAssignmentStatus.Unassigned, assignments[ids[2]].Status);
                    Assert.IsFalse(assignments[ids[2]].Retest);
                    pages.SelectedTab = Field<TabPage>(form, "imagesPage");
                    Assert.IsTrue(form.ImageBrowser.Visible);
                    Assert.AreSame(pages.SelectedTab, form.ImageBrowser.Parent);
                    CollectionAssert.AreEqual(new[] { ids[2] }, form.ImageBrowser.SelectedImageIds.ToArray());
                }
            }
            finally
            {
                Cursor.Position = originalCursor;
                Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        public void Dataset_class_filter_preserves_only_visible_selected_images_and_resets_for_another_set()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            Point originalCursor = Cursor.Position;
            try
            {
                string firstPath = Path.Combine(directory, "batch-one.png");
                string secondPath = Path.Combine(directory, "batch-two.png");
                string outsideSearchPath = Path.Combine(directory, "outside.png");
                CreateSolidImage(firstPath, Color.Red);
                CreateSolidImage(secondPath, Color.Blue);
                CreateSolidImage(outsideSearchPath, Color.Green);
                using (var store = ProjectStore.Create(Path.Combine(directory, "project.neurocle")))
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    string[] ids = store.ImportFiles(new[] { firstPath, secondPath, outsideSearchPath }).Select(image => image.Id).ToArray();
                    AnnotationSet first = store.CreateAnnotationSet("first", AnnotationSetType.Cla);
                    AnnotationSet second = store.CreateAnnotationSet("second", AnnotationSetType.Cla);
                    AnnotationClass sharedName = store.GetClasses(first.Id).Single();
                    AnnotationClass unused = store.AddClass(first.Id, "unused", "#123456");
                    store.SetClaClass(first.Id, ids[0], sharedName.Id);
                    store.SetClaClass(first.Id, ids[1], sharedName.Id);
                    store.SetClaClass(second.Id, ids[0], store.GetClasses(second.Id).Single().Id);

                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    TabControl pages = Field<TabControl>(form, "pages");
                    TabPage datasetPage = Field<TabPage>(form, "datasetPage");
                    pages.SelectedTab = datasetPage;
                    ComboBox sets = Field<ComboBox>(form, "datasetAnnotationSets");
                    sets.SelectedItem = AnnotationSet(sets, first.Id);
                    ComboBox filter = Field<ComboBox>(form.DatasetAssignments, "classFilter");
                    ListView list = Field<ListView>(form.DatasetAssignments, "list");
                    CollectionAssert.AreEquivalent(new[] { Strings.DatasetFilterAll, sharedName.Name, unused.Name }, filter.Items.Cast<string>().ToArray());
                    filter.SelectedItem = unused.Name;
                    Assert.AreEqual(0, list.VirtualListSize);
                    filter.SelectedItem = sharedName.Name;
                    TextBox search = Field<TextBox>(form.DatasetAssignments, "fileNameSearch");
                    search.Text = "batch";
                    list.SelectedIndices.Add(0);
                    list.SelectedIndices.Add(1);

                    pages.SelectedTab = Field<TabPage>(form, "annotationPage");
                    form.ImageBrowser.SelectImages(new[] { ids[0] });
                    ListView browser = Field<ListView>(form.ImageBrowser, "list");
                    AnswerNativeConfirmation(OpenClearMenuItem(browser, Strings.DatasetClearClass, 1), true);
                    CollectionAssert.AreEqual(new[] { ids[1] }, form.DatasetAssignments.SelectedImageIds.ToArray());
                    Assert.AreEqual(1, list.VirtualListSize);
                    Assert.AreEqual(sharedName.Name, filter.SelectedItem);
                    Assert.AreEqual("batch", search.Text);

                    pages.SelectedTab = datasetPage;
                    AnswerNativeConfirmation(OpenClearMenuItem(list, Strings.DatasetClearClass, 1), true);
                    Assert.AreEqual(0, list.VirtualListSize);
                    Assert.AreEqual(0, form.DatasetAssignments.SelectedImageIds.Count);
                    Assert.AreEqual(sharedName.Name, filter.SelectedItem);
                    sets.SelectedItem = AnnotationSet(sets, second.Id);
                    Assert.AreEqual(Strings.DatasetFilterAll, filter.SelectedItem);
                    Assert.AreEqual(2, list.VirtualListSize);
                    Assert.AreEqual("batch", search.Text);
                }
            }
            finally
            {
                Cursor.Position = originalCursor;
                Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        [DataRow(AnnotationSetType.Cla)]
        [DataRow(AnnotationSetType.Obd)]
        [DataRow(AnnotationSetType.Seg)]
        public void Clear_class_from_the_right_click_menu_refreshes_current_annotations_without_extra_history(AnnotationSetType type)
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            Point originalCursor = Cursor.Position;
            try
            {
                string source = Path.Combine(directory, "source.png");
                CreateSolidImage(source, Color.Red);
                using (var store = ProjectStore.Create(Path.Combine(directory, "project.neurocle")))
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    ProjectImage image = store.ImportFiles(new[] { source }).Single();
                    AnnotationSet set = store.CreateAnnotationSet("inspection", type);
                    AnnotationClass label = store.GetClasses(set.Id).Single();
                    AnnotationSet otherSet = store.CreateAnnotationSet("other inspection", AnnotationSetType.Cla);
                    string otherClassId = store.GetClasses(otherSet.Id).Single().Id;
                    store.SetClaClass(otherSet.Id, image.Id, otherClassId);
                    store.SetDatasetAssignments(set.Id, new[] { image.Id }, DatasetAssignmentStatus.Train);
                    store.SetRetest(set.Id, new[] { image.Id }, true);
                    if (type == AnnotationSetType.Cla) store.SetClaClass(set.Id, image.Id, label.Id);
                    else if (type == AnnotationSetType.Obd) store.AddObdAnnotation(set.Id, image.Id, label.Id, 1, 1, 3, 3);
                    else store.AddSegRegion(set.Id, image.Id, label.Id, SegRegionType.Rect, 1, 1, 3, 3);

                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    Field<TabControl>(form, "pages").SelectedTab = Field<TabPage>(form, "annotationPage");
                    ComboBox sets = Field<ComboBox>(form, "annotationSets");
                    sets.SelectedItem = AnnotationSet(sets, set.Id);
                    ListView browser = Field<ListView>(form.ImageBrowser, "list");
                    browser.SelectedIndices.Add(0);
                    string imagePath = Path.Combine(store.ImagesDirectory, image.ManagedFileName);
                    DateTime deadline = DateTime.UtcNow.AddSeconds(5);
                    while (form.AnnotationCanvas.LoadedImagePath != imagePath && DateTime.UtcNow < deadline)
                    {
                        System.Windows.Forms.Application.DoEvents();
                        Thread.Sleep(10);
                    }
                    Assert.AreEqual(imagePath, form.AnnotationCanvas.LoadedImagePath);
                    AssertClearClassDisplay(form, browser, type, label.Name, true);

                    AnswerNativeConfirmation(OpenClearMenuItem(browser, Strings.DatasetClearClass, 1), false);
                    AssertClearClassDisplay(form, browser, type, label.Name, true);
                    var prompt = AnswerNativeConfirmation(OpenClearMenuItem(browser, Strings.DatasetClearClass, 1), true);
                    Assert.AreEqual(Strings.DatasetClearClass, prompt.Caption);
                    AssertClearClassDisplay(form, browser, type, label.Name, false);
                    AnswerNativeConfirmation(OpenClearMenuItem(browser, Strings.DatasetClearClass, 1), true);
                    AssertClearClassDisplay(form, browser, type, label.Name, false);

                    Assert.AreEqual(label.Id, store.GetClasses(set.Id).Single().Id);
                    Assert.AreEqual(otherClassId, store.GetClaClassId(otherSet.Id, image.Id));
                    Assert.AreEqual(imagePath, form.AnnotationCanvas.LoadedImagePath);
                    CollectionAssert.AreEqual(new[] { image.Id }, form.ImageBrowser.SelectedImageIds.ToArray());
                    DatasetAssignment assignment = store.GetDatasetAssignments(set.Id).Single();
                    Assert.AreEqual(DatasetAssignmentStatus.Train, assignment.Status);
                    Assert.IsTrue(assignment.Retest);

                    Assert.IsTrue(store.Undo(set.Id));
                    if (type == AnnotationSetType.Cla)
                    {
                        Assert.IsNull(store.GetClaClassId(set.Id, image.Id));
                        Assert.IsFalse(store.GetDatasetAssignments(set.Id).Single().Retest);
                    }
                    else
                    {
                        Assert.AreEqual(1, store.GetImageAnnotationSummaries(set.Id).Single().AnnotationCount);
                        Assert.IsTrue(store.Undo(set.Id));
                        Assert.IsFalse(store.GetImageAnnotationSummaries(set.Id).Any(summary => summary.AnnotationCount > 0));
                    }
                }
            }
            finally
            {
                Cursor.Position = originalCursor;
                Directory.Delete(directory, true);
            }
        }

        private static void AssertClearClassDisplay(MainForm form, ListView browser, AnnotationSetType type, string className, bool hasAnnotation)
        {
            string expectedClass = hasAnnotation ? className : string.Empty;
            Assert.AreEqual(expectedClass, browser.Items[0].SubItems[2].Text);
            ListView assignments = Field<ListView>(form.DatasetAssignments, "list");
            Assert.AreEqual(expectedClass, assignments.Items[0].SubItems[3].Text);
            Assert.AreEqual(hasAnnotation ? Strings.DatasetFilterAnnotated : Strings.DatasetFilterEmpty, assignments.Items[0].SubItems[4].Text);
            if (type == AnnotationSetType.Cla)
            {
                ClassLabelButton button = Field<FlowLayoutPanel>(form, "annotationClasses").Controls.OfType<ClassLabelButton>().Single();
                Assert.AreEqual(hasAnnotation, button.IsActive);
                return;
            }
            string expectedCount = hasAnnotation ? "1" : string.Empty;
            Assert.AreEqual(expectedCount, browser.Items[0].SubItems[3].Text);
            Assert.AreEqual(expectedCount, assignments.Items[0].SubItems[5].Text);
            int count = type == AnnotationSetType.Obd ? form.AnnotationCanvas.ObdAnnotations.Count : form.AnnotationCanvas.SegRegions.Count;
            Assert.AreEqual(hasAnnotation ? 1 : 0, count);
        }

        [STATestMethod]
        public void Split_buttons_are_enabled_only_with_available_images_in_their_scope()
        {
            using (var form = new Form())
            using (var assignments = new DatasetAssignmentControl())
            {
                form.ClientSize = new Size(1200, 650);
                assignments.Dock = DockStyle.Fill;
                form.Controls.Add(assignments);
                form.Show();
                ListView list = Field<ListView>(assignments, "list");
                Button selected = Field<Button>(assignments, "splitSelectedButton");
                Button all = Field<Button>(assignments, "splitAllButton");
                Assert.IsFalse(selected.Enabled);
                Assert.IsFalse(all.Enabled);

                var missing = new ProjectImage("missing", "missing.png", "missing.png", "missing", 10, 10, 1, true);
                var available = new ProjectImage("available", "available.png", "available.png", "available", 10, 10, 2);
                var missingRow = new DatasetRow(missing, new DatasetAssignment("set", missing.Id, DatasetAssignmentStatus.Unassigned, false), new string[0], 0);
                var availableRow = new DatasetRow(available, new DatasetAssignment("set", available.Id, DatasetAssignmentStatus.Unassigned, false), new string[0], 0);
                assignments.LoadRows(new[] { missingRow });
                list.SelectedIndices.Add(0);
                Assert.IsFalse(selected.Enabled);
                Assert.IsFalse(all.Enabled);

                assignments.LoadRows(new[] { missingRow, availableRow });
                Assert.IsFalse(selected.Enabled);
                Assert.IsTrue(all.Enabled);
                list.SelectedIndices.Add(1);
                Assert.IsTrue(selected.Enabled);
                Field<TextBox>(assignments, "fileNameSearch").Text = "no-match";
                Assert.AreEqual(0, list.VirtualListSize);
                Assert.IsFalse(selected.Enabled);
                Assert.IsTrue(all.Enabled);
            }
        }

        [STATestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Random_split_respects_scope_cancel_and_refreshes_both_lists(bool splitAll)
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                Color[] colors = { Color.Red, Color.Blue, Color.Green, Color.Yellow, Color.Orange, Color.Purple };
                string[] paths = colors.Select((color, index) =>
                {
                    string path = Path.Combine(directory, $"image-{index}.png");
                    CreateSolidImage(path, color);
                    return path;
                }).ToArray();
                using (var store = ProjectStore.Create(Path.Combine(directory, "project.neurocle")))
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    ProjectImage[] images = store.ImportFiles(paths).ToArray();
                    AnnotationSet set = store.CreateAnnotationSet("inspection", AnnotationSetType.Cla);
                    string classId = store.GetClasses(set.Id).Single().Id;
                    store.SetClaClass(set.Id, images[0].Id, classId);
                    store.SetRetest(set.Id, new[] { images[0].Id }, true);
                    store.SetDatasetAssignments(set.Id, new[] { images[2].Id }, DatasetAssignmentStatus.NotUsed);
                    File.Delete(Path.Combine(store.ImagesDirectory, images[2].ManagedFileName));
                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    Field<TabControl>(form, "pages").SelectedTab = Field<TabPage>(form, "datasetPage");
                    ListView list = Field<ListView>(form.DatasetAssignments, "list");
                    if (splitAll)
                    {
                        Field<TextBox>(form.DatasetAssignments, "fileNameSearch").Text = "no-match";
                        Assert.AreEqual(0, list.VirtualListSize);
                    }
                    else
                    {
                        for (int index = 0; index < 3; index++) list.SelectedIndices.Add(index);
                    }
                    Field<NumericUpDown>(form.DatasetAssignments, "trainPercent").Value = 60;
                    Button split = Field<Button>(form.DatasetAssignments, splitAll ? "splitAllButton" : "splitSelectedButton");
                    Assert.IsTrue(split.Enabled);
                    string title = splitAll ? Strings.DatasetSplitAll : Strings.DatasetSplitSelected;
                    int eligibleCount = splitAll ? 5 : 2;
                    string expectedPrompt = string.Format(splitAll ? Strings.DatasetSplitAllConfirm : Strings.DatasetSplitSelectedConfirm, eligibleCount);

                    var canceled = AnswerNativeDialogs(split.PerformClick, new[] { DialogResult.Cancel }).Single();
                    Assert.AreEqual(title, canceled.Caption);
                    StringAssert.Contains(canceled.Text, expectedPrompt);
                    Assert.AreEqual(5, store.GetDatasetAssignments(set.Id).Count(value => value.Status == DatasetAssignmentStatus.Unassigned));

                    DatasetAssignmentStatus?[] browserAtWarning = null;
                    DatasetAssignmentStatus[] datasetAtWarning = null;
                    var accepted = AnswerNativeDialogs(split.PerformClick, new[] { DialogResult.OK, DialogResult.None }, index =>
                    {
                        if (index != 1) return;
                        browserAtWarning = form.ImageBrowser.Rows.Select(row => row.DatasetStatus).ToArray();
                        datasetAtWarning = form.DatasetAssignments.Rows.Select(row => row.Assignment.Status).ToArray();
                    });
                    Assert.AreEqual(title, accepted[0].Caption);
                    Assert.AreEqual(Strings.DatasetSplitWarning, accepted[1].Caption);
                    StringAssert.Contains(accepted[1].Text, Strings.DatasetSplitCannotMeet);
                    var assignments = store.GetDatasetAssignments(set.Id).ToDictionary(row => row.ImageId, StringComparer.Ordinal);
                    Assert.AreEqual(splitAll ? 2 : 0, assignments.Values.Count(row => row.Status == DatasetAssignmentStatus.Train));
                    Assert.AreEqual(splitAll ? 3 : 2, assignments.Values.Count(row => row.Status == DatasetAssignmentStatus.Test));
                    Assert.AreEqual(DatasetAssignmentStatus.NotUsed, assignments[images[2].Id].Status);
                    Assert.IsTrue(assignments[images[0].Id].Retest);
                    Assert.AreEqual(classId, store.GetClaClassId(set.Id, images[0].Id));
                    CollectionAssert.AreEqual(images.Select(image => (DatasetAssignmentStatus?)assignments[image.Id].Status).ToArray(), browserAtWarning);
                    CollectionAssert.AreEqual(images.Select(image => assignments[image.Id].Status).ToArray(), datasetAtWarning);
                    foreach (ImageListRow row in form.ImageBrowser.Rows)
                        Assert.AreEqual(assignments[row.Image.Id].Status, row.DatasetStatus);
                    foreach (DatasetRow row in form.DatasetAssignments.Rows)
                        Assert.AreEqual(assignments[row.Image.Id].Status, row.Assignment.Status);
                    if (splitAll) Assert.AreEqual(0, list.VirtualListSize);
                    else
                    {
                        Assert.AreEqual(Strings.DatasetTest, list.Items[0].SubItems[2].Text);
                        Assert.AreEqual(Strings.DatasetTest, list.Items[1].SubItems[2].Text);
                        Assert.AreEqual(Strings.DatasetUnassigned, list.Items[3].SubItems[2].Text);
                    }
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private static ToolStripMenuItem OpenClearMenuItem(ListView browser, string commandName, int count)
        {
            Rectangle bounds = browser.GetItemRect(0);
            Point location = browser.PointToScreen(new Point(bounds.Left + 8, bounds.Top + bounds.Height / 2));
            Cursor.Position = location;
            const int contextMenuMessage = 0x007B;
            int coordinates = (location.X & 0xffff) | (location.Y << 16);
            SendNativeMessage(browser.Handle, contextMenuMessage, browser.Handle, new IntPtr(coordinates));
            ContextMenuStrip menu = browser.ContextMenuStrip;
            Assert.IsTrue(menu.Visible);
            return menu.Items.OfType<ToolStripMenuItem>().Single(command => command.Text == $"{commandName} ({count})");
        }

        private static (string Caption, string Text) AnswerNativeConfirmation(ToolStripMenuItem item, bool confirm)
        {
            return AnswerNativeDialogs(item.PerformClick, new[] { confirm ? DialogResult.OK : DialogResult.Cancel }).Single();
        }

        private static IReadOnlyList<(string Caption, string Text)> AnswerNativeDialogs(Action command, DialogResult[] answers, Action<int> inspect = null)
        {
            var prompts = new List<(string Caption, string Text)>();
            var handledWindows = new HashSet<IntPtr>();
            string unexpectedDialog = null;
            Exception inspectionFailure = null;
            using (var timer = new System.Windows.Forms.Timer { Interval = 20 })
            {
                timer.Tick += (sender, args) =>
                {
                    EnumThreadWindows(GetCurrentThreadId(), (window, parameter) =>
                    {
                        var windowClass = new StringBuilder(32);
                        GetClassName(window, windowClass, windowClass.Capacity);
                        if (windowClass.ToString() != "#32770" || !IsWindowVisible(window) || !handledWindows.Add(window)) return true;
                        const int closeMessage = 0x0010;
                        if (prompts.Count < answers.Length)
                        {
                            var details = new List<string>();
                            IntPtr label = IntPtr.Zero;
                            while ((label = FindWindowEx(window, label, "Static", null)) != IntPtr.Zero)
                                details.Add(WindowText(label));
                            int index = prompts.Count;
                            int buttonId = (int)answers[index];
                            prompts.Add((WindowText(window), string.Join(Environment.NewLine, details)));
                            try { inspect?.Invoke(index); }
                            catch (Exception exception) { inspectionFailure = exception; }
                            if (buttonId == (int)DialogResult.None)
                            {
                                if (PostNativeMessage(window, closeMessage, IntPtr.Zero, IntPtr.Zero)) return false;
                            }
                            IntPtr button = GetDlgItem(window, buttonId);
                            if (button != IntPtr.Zero)
                            {
                                const int commandMessage = 0x0111;
                                if (PostNativeMessage(window, commandMessage, new IntPtr(buttonId), button)) return false;
                            }
                        }
                        unexpectedDialog = WindowText(window);
                        SendNativeMessage(window, closeMessage, IntPtr.Zero, IntPtr.Zero);
                        return false;
                    }, IntPtr.Zero);
                };
                timer.Start();
                command();
            }
            Assert.AreEqual(answers.Length, prompts.Count, "All expected native dialogs must open.");
            Assert.IsNull(unexpectedDialog, "Unexpected native dialog or missing confirmation button: " + unexpectedDialog
                + ". Captured: " + string.Join(", ", prompts.Select(prompt => prompt.Caption)));
            if (inspectionFailure != null) throw inspectionFailure;
            return prompts;
        }

        private static string WindowText(IntPtr window)
        {
            var text = new StringBuilder(512);
            GetWindowText(window, text, text.Capacity);
            return text.ToString();
        }

        private delegate bool EnumThreadWindowCallback(IntPtr window, IntPtr parameter);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern bool EnumThreadWindows(uint threadId, EnumThreadWindowCallback callback, IntPtr parameter);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, StringBuilder className, int count);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, StringBuilder text, int count);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string caption);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDlgItem(IntPtr parent, int id);

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendNativeMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll", EntryPoint = "PostMessageW")]
        private static extern bool PostNativeMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [TestMethod]
        public void Undo_refreshes_dataset_annotation_counts_for_the_selected_set()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "project.neurocle");
            string source = Path.Combine(directory, "source.png");
            ProjectStore store = null;
            Directory.CreateDirectory(directory);
            try
            {
                CreateSolidImage(source, Color.Red);
                store = ProjectStore.Create(path);
                ProjectImage image = store.ImportFiles(new[] { source }).Single();
                AnnotationSet set = store.CreateAnnotationSet("boxes", AnnotationSetType.Obd);
                store.AddObdAnnotation(set.Id, image.Id, store.GetClasses(set.Id).Single().Id, 1, 1, 3, 3);
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    Invoke(form, "ReplaceProject", store);
                    Field<TabControl>(form, "pages").SelectedTab = Field<TabPage>(form, "annotationPage");
                    Invoke(form, "RefreshDatasetAssignments");
                    Invoke(form, "RefreshImageBrowser");
                    Assert.AreEqual(1, form.DatasetAssignments.Rows.Single().AnnotationCount);
                    ImageListRow beforeUndo = form.ImageBrowser.Rows.Single();
                    Assert.AreEqual(1, beforeUndo.AnnotationCount);
                    Assert.IsTrue(beforeUndo.ShowAnnotationCount);
                    Assert.AreEqual("class1", string.Join(",", beforeUndo.ClassNames));
                    Invoke(form, "UndoOrRedoSelectedAnnotationSet", false);
                    Assert.AreEqual(0, form.DatasetAssignments.Rows.Single().AnnotationCount);
                    Assert.AreEqual(0, form.ImageBrowser.Rows.Single().AnnotationCount);
                }
            }
            finally
            {
                store?.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [TestMethod]
        public void Cla_edits_and_clear_refresh_image_browser_classes_immediately()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "project.neurocle");
            string source = Path.Combine(directory, "source.png");
            ProjectStore store = null;
            Directory.CreateDirectory(directory);
            try
            {
                CreateSolidImage(source, Color.Red);
                store = ProjectStore.Create(path);
                ProjectImage image = store.ImportFiles(new[] { source }).Single();
                AnnotationSet set = store.CreateAnnotationSet("classes", AnnotationSetType.Cla);
                AnnotationClass other = store.AddClass(set.Id, "other", "#123456");
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    System.Windows.Forms.Application.DoEvents();
                    Field<ListView>(form.ImageBrowser, "list").SelectedIndices.Add(0);
                    System.Windows.Forms.Application.DoEvents();
                    FlowLayoutPanel classes = Field<FlowLayoutPanel>(form, "annotationClasses");
                    Click(classes.Controls.OfType<Button>().Single(button => button.Text == "class1"));
                    CollectionAssert.AreEqual(new[] { "class1" }, form.ImageBrowser.Rows.Single().ClassNames.ToArray());
                    Assert.AreEqual("class1", form.AnnotationCanvas.ClassificationLabel);
                    Click(classes.Controls.OfType<Button>().Single(button => button.Text == other.Name));
                    CollectionAssert.AreEqual(new[] { other.Name }, form.ImageBrowser.Rows.Single().ClassNames.ToArray());
                    Assert.AreEqual(other.Name, form.AnnotationCanvas.ClassificationLabel);
                    Invoke(form, "ClearDatasetClasses", (IReadOnlyList<string>)new[] { image.Id });
                    Assert.AreEqual(0, form.ImageBrowser.Rows.Single().ClassNames.Count);
                    Assert.IsNull(form.AnnotationCanvas.ClassificationLabel);
                }
            }
            finally
            {
                store?.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        public void Cla_batch_assignment_refreshes_successful_rows_without_opening_a_results_window()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "project.neurocle");
            string[] sources = { Path.Combine(directory, "first.png"), Path.Combine(directory, "second.png"), Path.Combine(directory, "third.png"), Path.Combine(directory, "unselected.png") };
            ProjectStore store = null;
            Directory.CreateDirectory(directory);
            try
            {
                foreach (string source in sources) CreateSolidImage(source, Color.Red);
                store = ProjectStore.Create(path);
                ProjectImage[] images = store.ImportFiles(sources).ToArray();
                AnnotationSet set = store.CreateAnnotationSet("classes", AnnotationSetType.Cla);
                AnnotationClass original = store.GetClasses(set.Id).Single();
                AnnotationClass target = store.AddClass(set.Id, "target", "#123456");
                AnnotationClass rejectedTarget = store.AddClass(set.Id, "rejected", "#654321");
                foreach (ProjectImage image in images) store.SetClaClass(set.Id, image.Id, original.Id);
                store.Save();
                store.Dispose();
                store = ProjectStore.Open(path);
                CreateClaAssignmentTrigger(store, "FailSecondClaAssignment", images[1].Id);

                using (var form = new MainForm(new ProjectLifecycle(), new DiagnosticLog(Path.Combine(directory, "logs"))))
                {
                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    form.Controls.OfType<TabControl>().Single().SelectedIndex = 1;
                    System.Windows.Forms.Application.DoEvents();
                    ListView list = Field<ListView>(form.ImageBrowser, "list");
                    string[] selection = images.Take(3).Select(image => image.Id).ToArray();
                    form.ImageBrowser.SelectImages(selection);
                    System.Windows.Forms.Application.DoEvents();
                    CollectionAssert.AreEquivalent(selection, form.ImageBrowser.SelectedImageIds.ToArray());
                    Assert.AreEqual(images[0].Id, Field<string>(form, "selectedImageId"), "The first selected image must remain the current canvas image.");

                    ClickClassWithoutResultWindow(form, target.Name);
                    CollectionAssert.AreEqual(new[] { target.Name, original.Name, target.Name, original.Name },
                        Enumerable.Range(0, list.VirtualListSize).Select(index => list.Items[index].SubItems[2].Text).ToArray());
                    Assert.AreEqual(target.Id, store.GetClaClassId(set.Id, images[0].Id));
                    Assert.AreEqual(original.Id, store.GetClaClassId(set.Id, images[1].Id), "The failed image must keep its prior class.");
                    Assert.AreEqual(target.Id, store.GetClaClassId(set.Id, images[2].Id), "Processing must continue after the failed image.");
                    Assert.AreEqual(original.Id, store.GetClaClassId(set.Id, images[3].Id), "An unselected row must keep its class.");
                    CollectionAssert.AreEquivalent(selection, form.ImageBrowser.SelectedImageIds.ToArray());
                    CollectionAssert.AreEqual(new[] { target.Name }, form.ImageBrowser.Rows.Single(row => row.Image.Id == images[0].Id).ClassNames.ToArray());
                    Assert.IsFalse(store.CanUndo(set.Id));
                    Assert.IsFalse(store.CanRedo(set.Id));

                    DropClaAssignmentTrigger(store);
                    CreateClaAssignmentTrigger(store, "FailAllClaAssignments", null);
                    ClickClassWithoutResultWindow(form, rejectedTarget.Name);
                    CollectionAssert.AreEqual(new[] { target.Name, original.Name, target.Name, original.Name },
                        Enumerable.Range(0, list.VirtualListSize).Select(index => list.Items[index].SubItems[2].Text).ToArray());
                    Assert.AreEqual(target.Id, store.GetClaClassId(set.Id, images[0].Id));
                    Assert.AreEqual(original.Id, store.GetClaClassId(set.Id, images[1].Id));
                    Assert.AreEqual(target.Id, store.GetClaClassId(set.Id, images[2].Id));

                    DropClaAssignmentTrigger(store);
                    ClickClassWithoutResultWindow(form, target.Name);
                    CollectionAssert.AreEqual(new[] { target.Name, target.Name, target.Name, original.Name },
                        Enumerable.Range(0, list.VirtualListSize).Select(index => list.Items[index].SubItems[2].Text).ToArray());
                    foreach (string imageId in selection) Assert.AreEqual(target.Id, store.GetClaClassId(set.Id, imageId));
                    Assert.AreEqual(original.Id, store.GetClaClassId(set.Id, images[3].Id));

                    form.ImageBrowser.SelectImages(new[] { images[0].Id });
                    ClickClassWithoutResultWindow(form, original.Name);
                    Assert.AreEqual(original.Name, list.Items[0].SubItems[2].Text);
                    Assert.AreEqual(original.Id, store.GetClaClassId(set.Id, images[0].Id));
                    Assert.AreEqual(target.Id, store.GetClaClassId(set.Id, images[1].Id));
                }
            }
            finally
            {
                store?.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        public void Dataset_page_annotation_set_selector_stays_synchronized_and_refreshes_rows()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "project.neurocle");
            string source = Path.Combine(directory, "source.png");
            ProjectStore store = null;
            Directory.CreateDirectory(directory);
            try
            {
                CreateSolidImage(source, Color.Red);
                store = ProjectStore.Create(path);
                ProjectImage image = store.ImportFiles(new[] { source }).Single();
                AnnotationSet annotated = store.CreateAnnotationSet("annotated", AnnotationSetType.Obd);
                AnnotationSet empty = store.CreateAnnotationSet("empty", AnnotationSetType.Obd);
                store.AddObdAnnotation(annotated.Id, image.Id, store.GetClasses(annotated.Id).Single().Id, 1, 1, 3, 3);
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    Invoke(form, "ReplaceProject", store);
                    ComboBox annotationSelector = Field<ComboBox>(form, "annotationSets");
                    ComboBox datasetSelector = Field<ComboBox>(form, "datasetAnnotationSets");
                    form.Size = new Size(1366, 768);
                    form.Show();
                    form.Controls.OfType<TabControl>().Single().SelectedIndex = 2;
                    System.Windows.Forms.Application.DoEvents();
                    Assert.IsTrue(datasetSelector.Visible);
                    Assert.IsTrue(datasetSelector.Bounds.Width > 0 && datasetSelector.Bounds.Height > 0);

                    annotationSelector.SelectedItem = AnnotationSet(annotationSelector, empty.Id);
                    Assert.AreEqual(empty.Id, ((AnnotationSet)datasetSelector.SelectedItem).Id);
                    Assert.AreEqual(0, form.DatasetAssignments.Rows.Single().AnnotationCount);

                    SetField(form.AnnotationCanvas, "segLineStart", new PointF(2, 2));
                    datasetSelector.SelectedItem = AnnotationSet(datasetSelector, annotated.Id);
                    Assert.AreEqual(annotated.Id, ((AnnotationSet)annotationSelector.SelectedItem).Id);
                    Assert.AreEqual(1, form.DatasetAssignments.Rows.Single().AnnotationCount);
                    Assert.IsNull(Field<object>(form.AnnotationCanvas, "segLineStart"));
                }
            }
            finally
            {
                store?.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [TestMethod]
        public void Delete_annotation_set_rejects_another_existing_set_name_and_reports_the_reason()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "project.neurocle");
            ProjectStore store = null;
            Directory.CreateDirectory(directory);
            try
            {
                store = ProjectStore.Create(path);
                AnnotationSet selected = store.CreateAnnotationSet("selected", AnnotationSetType.Cla);
                AnnotationSet other = store.CreateAnnotationSet("other", AnnotationSetType.Cla);
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    Invoke(form, "ReplaceProject", store);
                    string warning = null;
                    SetField(form, "promptText", new Func<string, string>(message => other.Name));
                    SetField(form, "showDeleteWarning", new Action<string>(message => warning = message));

                    Invoke(form, "DeleteSelectedAnnotationSet");

                    CollectionAssert.AreEquivalent(new[] { selected.Id, other.Id }, store.GetAnnotationSets().Select(value => value.Id).ToArray());
                    StringAssert.Contains(warning, selected.Name);
                    Assert.AreEqual(selected.Id, ((AnnotationSet)Field<ComboBox>(form, "annotationSets").SelectedItem).Id);

                    SetField(form, "promptText", new Func<string, string>(message => selected.Name));
                    Invoke(form, "DeleteSelectedAnnotationSet");
                    CollectionAssert.AreEqual(new[] { other.Id }, store.GetAnnotationSets().Select(value => value.Id).ToArray());
                }
            }
            finally
            {
                store?.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        public void Class_menu_reuses_the_same_commands_and_geometry_in_every_theme()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                using (var store = ProjectStore.Create(Path.Combine(directory, "project.neurocle")))
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    AnnotationSet set = store.CreateAnnotationSet("金屬外觀", AnnotationSetType.Cla);
                    AnnotationClass savedClass = store.AddClass(set.Id, "刮痕", null);
                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    Field<TabControl>(form, "pages").SelectedIndex = 1;
                    var panel = Field<FlowLayoutPanel>(form, "annotationClasses");
                    var button = panel.Controls.OfType<ClassLabelButton>().Single(control => Equals(control.Tag, savedClass.Id));
                    var menu = button.ContextMenuStrip;
                    Rectangle[] bounds = null;
                    foreach (UiTheme theme in UiTheme.Choices)
                    {
                        Invoke(form, "ApplyAppearance", theme);
                        menu.Show(button, Point.Empty);
                        Assert.IsTrue(menu.Visible);
                        var items = menu.Items.Cast<ToolStripItem>().ToArray();
                        CollectionAssert.AreEqual(new[] { UiGlyph.Edit, UiGlyph.Color, UiGlyph.Delete }, items.Select(item => (UiGlyph)item.Tag).ToArray());
                        var itemBounds = items.Select(item => item.Bounds).ToArray();
                        if (bounds == null) bounds = itemBounds;
                        CollectionAssert.AreEqual(bounds, itemBounds);
                        menu.Close();
                    }

                    SetField(form, "promptText", new Func<string, string>(_ => null));
                    menu.Items[0].PerformClick();
                    Assert.AreEqual("刮痕", store.GetClasses(set.Id).Single(value => value.Id == savedClass.Id).Name);
                    SetField(form, "promptText", new Func<string, string>(_ => "表面刮痕"));
                    menu.Items[0].PerformClick();
                    Assert.AreEqual("表面刮痕", store.GetClasses(set.Id).Single(value => value.Id == savedClass.Id).Name);
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void Running_json_jobs_show_progress_only_in_the_work_queue(bool export)
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                using (var store = ProjectStore.Create(Path.Combine(directory, "queue.neurocle")))
                using (var form = new MainForm(new ProjectLifecycle(), new DiagnosticLog(Path.Combine(directory, "diagnostics"))))
                using (var started = new System.Threading.ManualResetEventSlim())
                using (var release = new System.Threading.ManualResetEventSlim())
                {
                    AnnotationSet set = store.CreateAnnotationSet("target", AnnotationSetType.Cla);
                    Invoke(form, "ReplaceProject", store);
                    Field<ImportJobQueue>(form, "importJobQueue").Dispose();
                    var queue = new ImportJobQueue((request, canceled, progress) =>
                    {
                        progress(new ImportJobProgress(1, 2, 1, 0));
                        started.Set();
                        release.Wait(TimeSpan.FromSeconds(5));
                        return new ImportJobResult(false, new string[0]);
                    });
                    SetField(form, "importJobQueue", queue);
                    string path = Path.Combine(directory, "target.json");
                    ImportJobRequest job = export ? (ImportJobRequest)new JsonExportJobRequest(set.Id, path)
                        : new AnnotationJsonImportJobRequest(path, set.Name, set.Id, set.Type, true, AnnotationImportMode.AddToAllImages, false, DatasetImportMode.AddToUnassignedImages, new string[0]);
                    form.Show();
                    form.Controls.OfType<TabControl>().Single().SelectedIndex = 1;
                    System.Windows.Forms.Application.DoEvents();
                    var import = Field<Button>(form, "importAnnotationButton");
                    var status = Field<Label>(form, "status");
                    string baselineStatus = status.Text;
                    try
                    {
                        queue.Enqueue(job);
                        Assert.IsTrue(started.Wait(TimeSpan.FromSeconds(5)));
                        Invoke(form, "ShowImportQueue");
                        Invoke(form, "ImageImportJobsChanged", queue.Jobs);
                        var queueForm = Field<ImportQueueForm>(form, "importQueueForm");
                        var card = Field<FlowLayoutPanel>(queueForm, "cardsPanel").Controls.OfType<ImportJobCardControl>().Single();
                        Assert.IsTrue(queueForm.Visible);
                        Assert.AreEqual("1 / 2", Field<Label>(card, "progressLabel").Text);
                        Assert.IsTrue(Field<ProgressBar>(card, "progressBar").Visible);
                        Assert.AreEqual(baselineStatus, status.Text);
                        Assert.IsFalse(System.Windows.Forms.Application.OpenForms.OfType<ImportProgressForm>().Any());
                        Assert.IsFalse(import.Enabled);
                    }
                    finally { release.Set(); }
                    Assert.IsTrue(queue.WaitUntilIdle(TimeSpan.FromSeconds(5)));
                    Invoke(form, "ImageImportJobsChanged", queue.Jobs);
                    Assert.IsTrue(import.Enabled);
                }
            }
            finally { Directory.Delete(directory, true); }
        }

        [TestMethod]
        public void Json_jobs_lock_only_their_target_annotation_set_for_editing()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "project.neurocle");
            ProjectStore store = null;
            ImportJobQueue queue = null;
            var started = new System.Threading.ManualResetEventSlim();
            var release = new System.Threading.ManualResetEventSlim();
            Directory.CreateDirectory(directory);
            try
            {
                store = ProjectStore.Create(path);
                AnnotationSet set = store.CreateAnnotationSet("target", AnnotationSetType.Cla);
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    Invoke(form, "ReplaceProject", store);
                    queue = new ImportJobQueue((request, cancellationRequested, progress) =>
                    {
                        started.Set();
                        release.Wait(TimeSpan.FromSeconds(5));
                        return new ImportJobResult(false, new string[0]);
                    });
                    SetField(form, "importJobQueue", queue);
                    queue.Enqueue(new JsonExportJobRequest(set.Id, Path.Combine(directory, "target.json")));
                    Assert.IsTrue(started.Wait(TimeSpan.FromSeconds(5)));
                    Assert.IsTrue((bool)Invoke(form, "IsSelectedAnnotationSetLocked"));
                    release.Set();
                    Assert.IsTrue(queue.WaitUntilIdle(TimeSpan.FromSeconds(5)));
                    Assert.IsFalse((bool)Invoke(form, "IsSelectedAnnotationSetLocked"));
                }
                queue = null;
            }
            finally
            {
                release.Set();
                queue?.Dispose();
                store?.Dispose();
                started.Dispose();
                release.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        public void Delete_selected_images_requires_confirmation_and_uses_only_explicit_selected_ids()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "project.neurocle");
            ProjectStore store = null;
            Directory.CreateDirectory(directory);
            try
            {
                string firstPath = Path.Combine(directory, "first.png");
                string secondPath = Path.Combine(directory, "second.png");
                string thirdPath = Path.Combine(directory, "third.png");
                CreateSolidImage(firstPath, Color.Red);
                CreateSolidImage(secondPath, Color.Green);
                CreateSolidImage(thirdPath, Color.Blue);
                store = ProjectStore.Create(path);
                ProjectImage[] images = store.ImportFiles(new[] { firstPath, secondPath, thirdPath }).ToArray();
                AnnotationSet cla = store.CreateAnnotationSet("classes", AnnotationSetType.Cla);
                AnnotationSet obd = store.CreateAnnotationSet("boxes", AnnotationSetType.Obd);
                store.SetClaClass(cla.Id, images[0].Id, store.GetClasses(cla.Id).Single().Id);
                store.AddObdAnnotation(obd.Id, images[2].Id, store.GetClasses(obd.Id).Single().Id, 1, 1, 3, 3);
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    System.Windows.Forms.Application.DoEvents();
                    ListView list = Field<ListView>(form.ImageBrowser, "list");
                    list.SelectedIndices.Add(0);
                    list.SelectedIndices.Add(2);
                    CollectionAssert.AreEqual(new[] { images[0].Id, images[2].Id }, form.ImageBrowser.SelectedImageIds.ToArray());
                    Button delete = form.Controls.Find("deleteSelectedImages", true).OfType<Button>().Single();
                    string prompt = null;
                    SetField(form, "confirmImageDeletion", new Func<string, bool>(message => { prompt = message; return false; }));

                    delete.PerformClick();
                    Assert.AreEqual(3, store.GetImages().Count);
                    StringAssert.Contains(prompt, "2");
                    StringAssert.Contains(prompt, "所有標註集");
                    StringAssert.Contains(prompt, "無法復原");

                    SetField(form, "confirmImageDeletion", new Func<string, bool>(message => true));
                    delete.PerformClick();
                    CollectionAssert.AreEqual(new[] { images[1].Id }, store.GetImages().Select(image => image.Id).ToArray());
                    Assert.AreEqual(1, store.GetImages().Single().Sequence);
                    Assert.IsNull(store.GetClaClassId(cla.Id, images[0].Id));
                    Assert.AreEqual(0, store.GetObdAnnotations(obd.Id, images[2].Id).Count);
                    Assert.AreEqual(1, form.ImageBrowser.Rows.Count);
                    Assert.IsNull(form.ImageCanvas.LoadedImagePath);
                    Assert.IsNull(form.AnnotationCanvas.LoadedImagePath);

                    SetField(form, "confirmImageDeletion", new Func<string, bool>(message => { Assert.Fail("Deletion confirmation must not appear without a selection."); return true; }));
                    delete.PerformClick();
                    Assert.AreEqual(1, store.GetImages().Count);
                }
            }
            finally
            {
                store?.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [STATestMethod]
        public void Delete_all_images_ignores_filter_and_selection_and_leaves_the_project_empty()
        {
            string directory = Path.Combine(Path.GetTempPath(), "Neurocle.Tests", Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "project.neurocle");
            ProjectStore store = null;
            Directory.CreateDirectory(directory);
            try
            {
                string firstPath = Path.Combine(directory, "first.png");
                string secondPath = Path.Combine(directory, "second.png");
                string thirdPath = Path.Combine(directory, "third.png");
                CreateSolidImage(firstPath, Color.Red);
                CreateSolidImage(secondPath, Color.Green);
                CreateSolidImage(thirdPath, Color.Blue);
                store = ProjectStore.Create(path);
                ProjectImage[] images = store.ImportFiles(new[] { firstPath, secondPath, thirdPath }).ToArray();
                AnnotationSet set = store.CreateAnnotationSet("boxes", AnnotationSetType.Obd);
                store.AddObdAnnotation(set.Id, images[0].Id, store.GetClasses(set.Id).Single().Id, 1, 1, 3, 3);
                using (var form = new MainForm(new ProjectLifecycle()))
                {
                    Invoke(form, "ReplaceProject", store);
                    form.Show();
                    System.Windows.Forms.Application.DoEvents();
                    TextBox search = Field<TextBox>(form.ImageBrowser, "search");
                    search.Text = "second";
                    Field<ListView>(form.ImageBrowser, "list").SelectedIndices.Add(0);
                    CollectionAssert.AreEqual(new[] { images[1].Id }, form.ImageBrowser.SelectedImageIds.ToArray());
                    Button delete = form.Controls.Find("deleteAllImages", true).OfType<Button>().Single();
                    string prompt = null;
                    SetField(form, "confirmImageDeletion", new Func<string, bool>(message => { prompt = message; return false; }));

                    delete.PerformClick();
                    Assert.AreEqual(3, store.GetImages().Count);
                    StringAssert.Contains(prompt, "全部 3 張");
                    StringAssert.Contains(prompt, "永久刪除");
                    StringAssert.Contains(prompt, "所有標註集");
                    StringAssert.Contains(prompt, "無法復原");

                    SetField(form, "confirmImageDeletion", new Func<string, bool>(message => true));
                    delete.PerformClick();
                    Assert.AreEqual(0, store.GetImages().Count);
                    Assert.AreEqual(0, store.GetDatasetAssignments(set.Id).Count);
                    Assert.IsFalse(store.CanUndo(set.Id));
                    Assert.AreEqual(0, form.ImageBrowser.Rows.Count);
                    Assert.AreEqual(0, form.DatasetAssignments.Rows.Count);
                    Assert.IsNull(form.ImageCanvas.LoadedImagePath);
                    Assert.IsNull(form.AnnotationCanvas.LoadedImagePath);

                    SetField(form, "confirmImageDeletion", new Func<string, bool>(message => { Assert.Fail("Deletion confirmation must not appear for an empty project."); return true; }));
                    delete.PerformClick();
                }
            }
            finally
            {
                store?.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private static void CreateClaAssignmentTrigger(ProjectStore store, string triggerName, string imageId)
        {
            store.CompleteOperation((connection, transaction) =>
            {
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    string imageCondition = imageId == null ? string.Empty : " WHEN NEW.ImageId = '" + imageId.Replace("'", "''") + "'";
                    command.CommandText = "CREATE TRIGGER " + triggerName + " BEFORE INSERT ON ClaAnnotation" + imageCondition + " BEGIN SELECT RAISE(ABORT, 'injected CLA batch failure'); END;";
                    command.ExecuteNonQuery();
                }
            });
        }

        private static void DropClaAssignmentTrigger(ProjectStore store)
        {
            store.CompleteOperation((connection, transaction) =>
            {
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText = "DROP TRIGGER IF EXISTS FailSecondClaAssignment; DROP TRIGGER IF EXISTS FailAllClaAssignments;";
                    command.ExecuteNonQuery();
                }
            });
        }

        private static void ClickClass(MainForm form, string className)
        {
            FlowLayoutPanel classes = Field<FlowLayoutPanel>(form, "annotationClasses");
            Click(classes.Controls.OfType<Button>().Single(button => button.Text == className));
        }

        private static void ClickClassWithoutResultWindow(MainForm form, string className)
        {
            var dialogs = new List<string>();
            using (var timer = new System.Windows.Forms.Timer { Interval = 25 })
            {
                timer.Tick += (sender, args) =>
                {
                    foreach (Form dialog in System.Windows.Forms.Application.OpenForms.Cast<Form>().Where(window => window.Owner == form).ToArray())
                    {
                        dialogs.Add(dialog.Text);
                        dialog.Close();
                    }
                };
                timer.Start();
                AnswerNativeDialogs(() =>
                {
                    ClickClass(form, className);
                    System.Windows.Forms.Application.DoEvents();
                }, Array.Empty<DialogResult>());
            }
            CollectionAssert.AreEqual(Array.Empty<string>(), dialogs, "CLA assignment must not open a result window.");
        }

        private static void CreateSolidImage(string path, Color color)
        {
            using (var bitmap = new Bitmap(10, 10))
            {
                bitmap.SetPixel(0, 0, color);
                bitmap.Save(path, ImageFormat.Png);
            }
        }

        private static object Invoke(object target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.NonPublic)
                .Single(candidate => candidate.Name == methodName && candidate.GetParameters().Length == arguments.Length);
            return method.Invoke(target, arguments);
        }

        private static T Field<T>(object target, string fieldName) where T : class
        {
            return (T)target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }

        private static AnnotationSet AnnotationSet(ComboBox values, string id)
        {
            return values.Items.Cast<AnnotationSet>().Single(value => value.Id == id);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static void Click(Button button)
        {
            typeof(Button).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(button, new object[] { EventArgs.Empty });
        }
    }
}
