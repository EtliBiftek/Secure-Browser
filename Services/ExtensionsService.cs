using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace PifoSecureBrowser.Services
{
    public class ExtensionsService
    {
        private static ExtensionsService? _instance;
        public static ExtensionsService Instance => _instance ??= new ExtensionsService();

        public event EventHandler? ExtensionsChanged;

        private class ExtensionsState
        {
            public bool AdBlockEnabled { get; set; } = true;
        }

        private readonly string _path;
        private ExtensionsState _state = new();

        private ExtensionsService()
        {
            _path = Path.Combine(AppPaths.AppDataRoot, "extensions.json");
            Load();
        }

        public bool IsAdBlockEnabled => _state.AdBlockEnabled;

        public void EnableAdBlock(bool enabled)
        {
            _state.AdBlockEnabled = enabled;
            Save();
            ExtensionsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void RemoveAdBlock()
        {
            _state.AdBlockEnabled = false;
            Save();
            ExtensionsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Load()
        {
            if (!File.Exists(_path)) { Save(); return; }
            var json = File.ReadAllText(_path);
            _state = JsonSerializer.Deserialize<ExtensionsState>(json) ?? new ExtensionsState();
        }

        public void Save()
        {
            var json = JsonSerializer.Serialize(_state, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_path, json);
        }
    }
}


