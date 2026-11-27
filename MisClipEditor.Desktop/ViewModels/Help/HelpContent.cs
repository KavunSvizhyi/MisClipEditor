using Avalonia.Controls;
using NAudio.SoundFont;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Help
{
    public sealed record HelpTopic(string Title, string Summary, string[] Steps, string? Video);

    public sealed record ShortcutItem(string Gesture, string Description);

    public sealed record ShortcutGroup(string Title, IReadOnlyList<ShortcutItem> Items);

    public static class HelpContent
    {
        public static IReadOnlyList<HelpTopic> Topics { get; } =
        [
            new("Creating and Opening a Project",
                "Get started from the start page.",
                [
                    "Enter a name, choose a resolution and frame rate, then select “Create Project.”",
                    "Rename the project by double-clicking its name at the top, pressing F2, or using the ≡ menu.",
                    "Open a saved project with “Open Project…” or by selecting it in Recent Projects.",
                    "Select the logo in the upper-left corner to return to the start page. If there are unsaved changes, the application will ask what to do with them."
                ],
                "creating.mp4"),

            new("Autosave and recovery",
                "Unsaved changes survive a crash or power loss.",
                [
                    "While a project has unsaved changes, it is autosaved in the background (every 15 seconds by default). You can turn autosave off or change the interval in Settings. Your project file is not touched: the autosave is a separate copy.",
                    "The Restore autosave card on the start page always offers the latest autosave: after an unexpected shutdown, after you save the project, and after you choose Don't save. Restore opens it as an unsaved project: save it with Ctrl+S to keep the changes.",
                    "If your project file was saved after the autosave, the restored project opens without a file path, so Ctrl+S asks where to save and your saved file is never overwritten by an older version.",
                    "The autosave is deleted only when you press Discard autosave. There is a single autosave slot: the next autosaved project replaces it, so restore before you start editing something else.",
                    "The Recent list shows a thumbnail of each project. It is created when you save a project and the first time you open an older one."
                ],
                "autosave.mp4"),

            new("Importing Files",
                "Import video and audio into the project before adding them to the timeline.",
                [
                    "Open the Media tab on the left and select Import. You can choose multiple files at once.",
                    "Video files display a thumbnail, while audio files display a music-note icon. The tile shows the duration.",
                    "A green checkmark in the corner of a tile means that the file is used on the timeline.",
                    "To remove a file from the project, select its tile and press Delete or right-click and select “Remove from Project.” Files used on the timeline cannot be removed."
                ],
                "import.mp4"),

            new("Missing Files",
                "If media files are moved or deleted, you can relink them without losing your edits.",
                [
                    "When you open a project, the app lists files that are missing from disk. In the Media tab, their tiles are marked “File not found,” and a banner at the top shows the count.",
                    "Right-click a tile and select “Find File…” to choose its new location. The app also searches for other missing files by name in the same folder and its subfolders.",
                    "Select “Choose Folder…” in the banner to search one folder for all missing files. Relinking can be undone with Ctrl+Z.",
                    "The new file must be the same type and at least as long as the portion used in the project. All clips, effects, and positions remain unchanged.",
                    "Export is unavailable while media used by the project is missing. The export window lists the missing files."
                ],
                "recovery.mp4"),

            new("Images",
                "Photos and images are imported like other files and placed on video tracks.",
                [
                    "In the Media tab, select Import and choose a PNG, JPG, BMP, WebP, or TIFF file. Its tile shows a thumbnail and the label “Photo.”",
                    "Drag an image onto a video track. Images are 5 seconds long by default; adjust the duration by trimming either edge of the clip.",
                    "You can move, scale, rotate, crop, and adjust the opacity of an image. You can also apply fade-in and fade-out effects, just like with video."
                ],
                "image.mp4"),

            new("Text and Shapes",
                "Use the Objects tab to add text, rectangles, and ellipses.",
                [
                    "Move the playhead to the desired position on the timeline and select an object card. The object is added there for 5 seconds and selected. Text is placed on a separate text track above video; shapes are placed on a video track.",
                    "You can also drag a card onto the timeline. Text lands on a text track and shapes on a video track. Drop it on the edge of a track or between tracks to create a new one. Alt turns off snapping.",
                    "In the inspector’s Object section, configure text, font, size, bold and italic styles, alignment, and colors. For shapes, configure fill, stroke (clear its color field to disable it), stroke width, and corner radius.",
                    "Canvas Width and Canvas Height set the object’s dimensions. You can then move, scale, rotate, and crop it in the player, just like video.",
                    "Upper tracks are layered above lower tracks. To select a smaller object layered over a larger one, click it in the player."
                ],
                "object.mp4"),

            new("Adding Clips to the Timeline",
                "Video goes on video tracks; audio goes on audio tracks.",
                [
                    "Drag a tile from the Media tab onto a track. A preview of the clip appears under the pointer.",
                    "A red preview means the clip cannot be placed there: the track type is wrong, or the track is occupied or locked.",
                    "Alternatively, right-click a tile and select “Add to Timeline.” The clip is added to the end of the first available track.",
                    "Hold Alt to disable snapping to nearby clips and the playhead."
                ],
                "adding.mp4"),

            new("Creating Tracks",
                "Create additional tracks by dragging.",
                [
                    "Drag a tile or clip to the top or bottom edge of a track, or into the gap between tracks. An insertion line appears.",
                    "Video creates a video track above audio tracks; audio creates an audio track. A red line means a track of that type cannot be created there.",
                    "Video creates a video track below text tracks and above audio tracks; audio creates an audio track, and text creates a text track at the top. A red line means a track of that type cannot be created there.",
                    "Upper video tracks cover lower ones. To remove an empty or unlocked track, right-click its header.",
                    "Moving a track’s last clip to another track removes the now-empty track. Double-click a track header to rename it."
                ],
                "track.mp4"),

            new("Moving and Trimming Clips",
                "Move and shorten clips with the mouse.",
                [
                    "Drag a clip to move it along its track or between tracks of the same type.",
                    "Point to either edge of a clip (↔ appears) and drag to trim it. A clip cannot be longer than its source file.",
                    "If a clip is very narrow, its trim handles are hidden. Zoom in on the timeline."
                ],
                "trim.mp4"),

            new("Splitting, Duplicating and Deleting Clips",
                "Split a clip at the desired position.",
                [
                    "Click the ruler to place the red playhead at the desired position. The playhead also moves to the point where you click a clip.",
                    "Select a clip and choose ✂ on the timeline toolbar or press S. The right part becomes selected.",
                    "Ctrl+D (or the ⧉ button) duplicates the selected clip. The copy is placed immediately to its right, and later clips on that track shift by the copy’s duration. The copy retains its effects, volume, and transform.",
                    "Delete the selected clip with 🗑 or the Delete key."
                ],
                "delete.mp4"),

            new("Selecting several clips",
                "Work with a group of clips at once.",
                [
                    "Ctrl+click adds a clip to the selection or removes it. Shift+click selects every clip in the row between the active clip and the one you clicked.",
                    "Drag a rectangle over an empty area of the timeline to select every clip it touches. Hold Ctrl or Shift to add to the current selection. Ctrl+A selects all clips, Esc clears the selection.",
                    "Drag any selected clip to move the whole group. All clips shift by the same time, and when each clip has a track of the same type at that offset, the group can also move to other tracks. Alt disables snapping.",
                    "Only the actions that fit every selected clip are available. For example, color adjust needs all clips to be on video tracks, volume needs audio in all of them, and delete, duplicate, cut and split need unlocked tracks.",
                    "With several clips selected the inspector shows only the sections that fit all of them (Audio). Effects from the left panel are added to every selected clip."
                ],
                "selection.mp4"),

            new("Flip and extract audio",
                "Mirror clips and pull the sound out of a video.",
                [
                    "Select visual clips (video, image, text, shape) and press Shift+H to flip them horizontally or Shift+V to flip them vertically. The buttons are on the timeline toolbar. Pressing it again on clips that are already flipped flips them back.",
                    "Select video clips with sound and press Ctrl+E (or the speaker button on the toolbar) to extract the audio. The sound is copied to a separate audio file without re-encoding, added to the Media panel and placed on the first free audio track at the same position. The video clip becomes completely silent.",
                    "Extracted audio files are stored in %LOCALAPPDATA%\\VideoEditor\\extracted-audio. Ctrl+Z undoes the whole extraction at once."
                ],
                "flip.mp4"),

            new("Copy and paste",
                "Clips can be copied and pasted at the playhead.",
                [
                    "Select clips and press Ctrl+C to copy or Ctrl+X to cut them. Ctrl+V pastes them at the playhead: the first copied clip lands on the playhead and the others keep their distances.",
                    "Each clip goes back to its original track if it is free there. Otherwise it goes to the first free track of the same type, or to a new track.",
                    "The clipboard belongs to the project: copied clips cannot be pasted into another project."
                ],
                "copy.mp4"),

            new("Gaps",
                "Empty space on a track can be removed.",
                [
                    "Hover an empty space between clips (or between the start of the track and the first clip). It lights up and shows a trash button. Click it to move all clips to the right of the gap on this track to the left.",
                    "The button at the left of the timeline toolbar removes all gaps on every unlocked track. Each track is closed separately, so clips on different tracks that were in sync may drift apart."
                ],
                "gap.mp4"),

            new("Zooming and Scrolling",
                "Zoom in on the timeline down to individual frames.",
                [
                    "Scroll over the tracks moves them vertically, just like scrolling over the track headers. The “−” and “+” buttons on the right side of the toolbar also change the zoom.",
                    "Shift + scroll moves the timeline horizontally.",
                    "Ctrl + scroll over the tracks to zoom. The time under the pointer stays in place."
                ],
                "scroll.png"),

            new("Effects",
                "Apply effects to the selected clip.",
                [
                    "Select a clip, open the Effects tab, and select a card: Fade In, Fade Out, or Color Adjustment.",
                    "The inspector opens to the right of the player. Use its sliders to set the duration (up to 4 s), brightness, contrast, and saturation.",
                    "The button beside a slider resets it to its default value. Select ✕ next to an effect to remove it.",
                    "Color Adjustment is available for video only, and each effect can be added to a clip once."
                ],
                "effect.mp4"),

            new("Inspector",
                "Clip settings live in sections on the right side.",
                [
                    "The strip on the right is always there. Select a clip and buttons for the sections that fit it appear: Object (text and shapes), Transform, Crop, Transition, Animation, Audio and Effects.",
                    "Click a button to open its panel. Click the active button again to collapse the panel. The clip stays selected.",
                    "Every slider has marked snap points. The thumb sticks to them when you drag past; hold Alt to move without snapping. The value button next to the slider resets it.",
                    "Drag the divider between the player and the panel to change its width. The width is remembered when you collapse and reopen the panel.",
                    "If a section does not fit the next clip you select, the first available one opens instead. When a later clip supports the section you chose, it comes back."
                ],
                "inspector.mp4"),

            new("Position, Scale, Rotation, Opacity, and Cropping",
                "A video clip is an object in the frame that you can move, scale, rotate, crop, and make transparent.",
                [
                    "Click a video in the player to select it. The clip is selected on the timeline, and the inspector opens on the right. Click an empty area of the frame to clear the selection.",
                    "Drag the object inside its frame to move it. Drag a corner handle to scale it; the opposite corner stays in place. Drag the handle above the top edge to rotate the object in 15° increments.",
                    "The handles in the middle of each side crop the object. Drag a handle inward to crop that side or outward to restore the cropped area. The visible content stays in place.",
                    "Hold Alt while dragging to disable snapping to the center, frame edges, 100% scale, and angle increments.",
                    "Set exact values with the inspector sliders: Position X, Position Y, Scale, Rotation, Opacity, and the four crop controls. Reset restores the default values; Fill Frame scales the visible area to cover the frame.",
                    "A smaller or transparent clip on an upper video track reveals lower tracks through empty areas, allowing picture-in-picture and overlays.",
                    "These controls are available only for clips on video tracks. The frame is hidden during playback."
                ],
                "rotation.mp4"),

            new("Keyframes",
                "Position, scale, rotation, and opacity can change over time.",
                [
                    "Select a clip and position the playhead over it at the desired time. Click the ◆ diamond in the inspector’s Position and Appearance section or press K. A yellow diamond appears on the clip, indicating that it is animated.",
                    "Move the playhead to another time and change the position, scale, rotation, or opacity using the frame in the player or the sliders. A new keyframe is created, and values transition smoothly between keyframes.",
                    "Use ◀ and ▶ to navigate to the previous or next keyframe. Press ◆ or K again while on a keyframe to remove it.",
                    "Clear Animation stops the animation and keeps the clip at its current position. Reset restores the default values and also removes the animation.",
                    "Keyframes move with the clip and remain in place when trimming. Splitting a clip creates a keyframe at the split point in both parts. A clip can have up to 30 keyframes.",
                    "On a keyframe, the Animation section lets you choose the easing to the next keyframe: Linear, Ease in, Ease out, Ease in-out or Hold (the value jumps when the next keyframe is reached). \"Apply easing to all keyframes\" sets the same easing everywhere.",
                    "Drag a yellow diamond on the clip to change when its keyframe happens. It cannot pass the neighboring keyframes or leave the clip, and Alt turns off snapping to the clip edges and the playhead. Clicking a diamond moves the playhead to that keyframe.",
                    "Clip cropping is not animated; it remains the same throughout the clip."
                ],
                "animation.mp4"),

            new("Speed",
                "Make a video or audio clip play slower or faster.",
                [
                    "Drag the slider between 0.1x and 4x. It snaps to the marked values (0.25x, 0.5x, 1x, 2x, 4x and a few more). The reset button returns to 1x.",
                    "A faster clip gets shorter and a slower clip gets longer. The clips after it on the same track move so they keep their distance from the clip's end. Clips on other tracks do not move.",
                    "The sound is retimed too and keeps its pitch. Fades keep their duration, and keyframes stretch together with the clip. A clip with a changed speed shows it (for example 2x) on the timeline.",
                    "Speed is not available for images, text and shapes. Ctrl+Z undoes a whole slider drag at once."
                ],
                "speed.mp4"),

            new("Transitions",
                "Blend two neighbouring clips on one track.",
                [
                    "Place two clips edge to edge on one track, open the Transitions panel and click a card. While the panel is open, the place where the transition will be added is highlighted on the timeline: the joint of the selected clip, or the joint nearest to the playhead.",
                    "You can also drag a card onto a joint on the timeline. The window the transition will take is highlighted while you drag. Dropping onto a joint that already has a transition replaces it.",
                    "The transition is centered on the joint, so the clips and the project length do not move. Each clip shows its own part of the transition as a translucent band at the joint. If a clip has no spare material beyond its trimmed range, its first or last frame is held during the transition. Images, text and shapes have unlimited spare material.",
                    "Select the second clip and open the Transition section on the right to change the type, set the duration (0.1 to 4 s, limited by the available material) or remove the transition. Audio is crossfaded automatically.",
                    "If you move the clips apart the transition pauses, and it comes back when they touch again. Ctrl+Z undoes every change."
                ],
                "transition.mp4"),

            new("Volume and Tracks",
                "Adjust audio for an individual clip or an entire track.",
                [
                    "Adjust a clip’s volume with the inspector slider (0–400%). The “100%” button restores the default.",
                    "🔇 in a track header mutes its audio, including audio from video clips on that track.",
                    "🔒 locks a track so its clips cannot be moved, trimmed, or changed."
                ],
                "block.mp4"),

            new("Preview",
                "The player shows how the finished video will look.",
                [
                    "Press Space to start or stop playback. Click the ruler to seek, or use ← and → to change frames.",
                    "The audio button below the player mutes preview audio only. It does not affect exports.",
                    "Preview quality is reduced and playback may stutter with demanding sources (such as 4K). This does not affect exports."
                ],
                "player.mp4"),

            new("Proxies for Preview",
                "Smaller copies of demanding videos make playback smoother.",
                [
                    "For video above Full HD resolution (such as 4K), the application creates a smaller copy (proxy) in the background and uses it in the player. The tile in the Media tab shows progress, such as “Proxy: 45%,” followed by “Proxy ready.”",
                    "Until the proxy is ready, preview uses the original file. Proxy creation runs in the background and does not block your work. Proxies are stored on disk and reused in future projects and sessions.",
                    "Exports always use the original files, so proxies do not affect the quality of the finished video.",
                    "In Settings, you can disable proxies, enable them for all videos (useful for demanding codecs such as HEVC, even at Full HD), and clear the cache."
                ],
                "proxi.mp4"),

            new("Saving and Undoing Changes",
                "You can undo changes at any time.",
                [
                    "Select ≡ → Save (Ctrl+S) or Save As… (Ctrl+Shift+S). The “Unsaved” indicator appears at the top when there are unsaved changes.",
                    "Ctrl+Z undoes the last change; Ctrl+Shift+Z or Ctrl+Y redoes it. Dragging a slider counts as one change.",
                    "The “Unsaved” indicator disappears when you undo all changes made since the last save."
                ],
                "save.mp4"),

            new("Export",
                "Create a finished video from the entire timeline.",
                [
                    "Select Export at the top or press Ctrl+Shift+E. The button is enabled when the timeline contains clips.",
                    "Choose the format, resolution, frame rate, and quality. Use Browse… to choose where to save the file.",
                    "Export progress and the estimated remaining time are displayed. Cancel Export stops the process and removes the incomplete output.",
                    "When the export finishes, Show in Folder opens the file in your file manager."
                ],
                "export.mp4"),

            new("Settings",
                "Configure the appearance and FFmpeg location in one window.",
                [
                    "Open Settings with the ⚙ button at the top or press Ctrl+,. Changes take effect immediately.",
                    "Choose the Dark, Light, or System theme. Select a preset accent color or enter a custom value in #RRGGBB format.",
                    "FFmpeg folder: if ffmpeg and ffprobe are in a different location, select it with Browse…. The application checks that both tools can start.",
                    "Export folder: this location is suggested first. If it is not set, the project folder is used."
                ],
                "settings.mp4")
        ];

        public static IReadOnlyList<ShortcutGroup> ShortcutGroups { get; } =
        [
            new("Project",
            [
                new("Ctrl + S", "Save"),
                new("Ctrl + Shift + S", "Save As…"),
                new("Ctrl + Shift + E", "Export video"),
                new("Ctrl + Z", "Undo"),
                new("Ctrl + Shift + Z  or  Ctrl + Y", "Redo"),
                new("F1", "Open Help"),
                new("F2", "Rename project"),
                new("Ctrl + ,", "Open Settings"),
            ]),

            new("Preview (when the workspace has focus)",
            [
                new("Space", "Play / pause"),
                new("←  /  →", "Previous / next frame"),
                new("Home", "Go to start"),
                new("End", "Go to end")
            ]),

            new("Timeline",
            [
                new("S", "Split the selected clip at the playhead"),
                new("Ctrl + D", "Duplicate the selected clip to the right of the original"),
                new("Delete", "Delete the selected clip"),
                new("K", "Add or remove a keyframe at the playhead position"),
                new("Double-click a track name", "Rename track"),
                new("Alt (while dragging)", "Disable snapping"),
                new("Scroll over tracks", "Scroll tracks vertically"),
                new("Shift + scroll", "Scroll through time"),
                new("Ctrl + scroll", "Change zoom"),
                new("Scroll over track headers", "Scroll tracks vertically"),
                new("Click or drag on the ruler", "Move the playhead"),
                new("Alt (dragging the player frame)", "Disable snapping"),
                new("Ctrl + click", "Add or remove a clip from the selection"),
                new("Shift + click", "Select all clips in the row up to the clicked one"),
                new("Drag on empty space", "Select all clips inside the rectangle"),
                new("Ctrl + A", "Select all clips"),
                new("Esc", "Clear the selection"),
                new("Ctrl + C / Ctrl + X / Ctrl + V", "Copy, cut and paste clips at the playhead"),
                new("Shift + H / Shift + V", "Flip the selected clips horizontally or vertically"),
                new("Ctrl + E", "Extract the audio from the selected video clips"),
                new("Drag a selected clip", "Move all selected clips together"),
                new("Drag a keyframe diamond", "Change the time of a keyframe")
            ]),

            new("Media",
            [
                new("Delete (selected tile)", "Remove the file from the project"),
                new("Drag a tile", "Add it to a track or create a new track")
            ]),

            new("Windows",
            [
                new("Enter (project name field)", "Create a project"),
                new("Esc", "Close Help, a dialog, or the export window (when not rendering)")
            ])
        ];
    }
}
