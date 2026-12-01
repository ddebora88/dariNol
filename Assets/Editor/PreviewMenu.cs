using UnityEditor;
using UnityEngine;

namespace DariNol.EditorTools
{
    /// <summary>Menu editor untuk mencoba event di luar musimnya dan menghapus save. Berlaku mulai Play berikutnya.</summary>
    public static class PreviewMenu
    {
        const string Key = "DariNol.PreviewSeason"; // -1 otomatis, 0 tanpa event, 1 Ramadan, 2 Lebaran
        const string Root = "Dari Nol/Pratinjau Event/";

        static void Set(int v) { EditorPrefs.SetInt(Key, v); }
        static bool Is(int v) { return EditorPrefs.GetInt(Key, -1) == v; }

        [MenuItem(Root + "Otomatis (kalender Hijriah)")] static void Auto() { Set(-1); }
        [MenuItem(Root + "Otomatis (kalender Hijriah)", true)] static bool AutoV() { Menu.SetChecked(Root + "Otomatis (kalender Hijriah)", Is(-1)); return true; }

        [MenuItem(Root + "Tanpa event")] static void None() { Set(0); }
        [MenuItem(Root + "Tanpa event", true)] static bool NoneV() { Menu.SetChecked(Root + "Tanpa event", Is(0)); return true; }

        [MenuItem(Root + "Ramadan")] static void Ramadan() { Set(1); }
        [MenuItem(Root + "Ramadan", true)] static bool RamadanV() { Menu.SetChecked(Root + "Ramadan", Is(1)); return true; }

        [MenuItem(Root + "Lebaran")] static void Lebaran() { Set(2); }
        [MenuItem(Root + "Lebaran", true)] static bool LebaranV() { Menu.SetChecked(Root + "Lebaran", Is(2)); return true; }

        [MenuItem("Dari Nol/Hapus Save")]
        static void DeleteSave()
        {
            if (!EditorUtility.DisplayDialog("Hapus save?", "Semua progres permainan di editor ini akan dihapus.", "Hapus", "Batal")) return;
            new DariNol.App.SaveStore().Delete();
            PlayerPrefs.DeleteAll();
            Debug.Log("Dari Nol: save dihapus.");
        }
    }
}
