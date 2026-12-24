namespace OpenLogix5000.Core.Model;

/// <summary>
/// Update 53: Studio 5000-style Undo/Redo for project edits. Snapshot-based: before each mutating
/// edit the caller captures a deep clone of the project (<see cref="Capture"/>); <see cref="Undo"/>
/// restores the previous snapshot and pushes the current one onto the redo stack, and vice versa.
///
/// Snapshot cloning is deliberate: Studio 5000's undo is likewise a full-state operation per edit
/// action, and a snapshot stack is trivially correct for a model this size (projects are small; the
/// stack is depth-capped). The cap (default 32) drops the oldest checkpoint when exceeded, matching
/// Studio's bounded undo depth.
///
/// Threading: single-threaded UI thread only (WinForms). Not thread-safe by design.
/// </summary>
public sealed class EditHistory
{
    private readonly Stack<Project> _undo = new();
    private readonly Stack<Project> _redo = new();
    private readonly int _maxDepth;

    public EditHistory(int maxDepth = 32) => _maxDepth = maxDepth;

    /// <summary>True when at least one undo checkpoint exists.</summary>
    public bool CanUndo => _undo.Count > 0;
    /// <summary>True when at least one redo checkpoint exists.</summary>
    public bool CanRedo => _redo.Count > 0;
    /// <summary>Number of stored undo checkpoints (diagnostics/tests).</summary>
    public int UndoDepth => _undo.Count;
    /// <summary>Number of stored redo checkpoints (diagnostics/tests).</summary>
    public int RedoDepth => _redo.Count;

    /// <summary>
    /// Capture the current project state as an undo checkpoint. Call BEFORE mutating the project.
    /// Clears the redo stack (a new edit invalidates the redo branch, matching Studio semantics).
    /// </summary>
    public void Capture(Project current)
    {
        if (current == null) return;
        _undo.Push(current.Clone());
        while (_undo.Count > _maxDepth)
        {
            // Drop the oldest: drain to a list, skip the first, rebuild.
            var items = _undo.ToList();
            items.Reverse(); // now oldest-first
            var trimmed = items.Skip(1).ToList();
            _undo.Clear();
            for (int i = trimmed.Count - 1; i >= 0; i--) _undo.Push(trimmed[i]);
        }
        _redo.Clear();
    }

    /// <summary>
    /// Undo the last edit: push <paramref name="current"/> onto the redo stack and return the
    /// previous snapshot to install as the live project. Returns null when nothing to undo.
    /// </summary>
    public Project? Undo(Project? current)
    {
        if (_undo.Count == 0) return null;
        if (current != null) _redo.Push(current.Clone());
        return _undo.Pop();
    }

    /// <summary>
    /// Redo the last undone edit: push <paramref name="current"/> onto the undo stack and return
    /// the next snapshot to install. Returns null when nothing to redo.
    /// </summary>
    public Project? Redo(Project? current)
    {
        if (_redo.Count == 0) return null;
        if (current != null) _undo.Push(current.Clone());
        return _redo.Pop();
    }

    /// <summary>Discard all checkpoints (e.g. on New/Open/Save — Studio clears undo on file open).</summary>
    public void Clear() { _undo.Clear(); _redo.Clear(); }
}