// See https://aka.ms/new-console-template for more information

using System.IO.Compression;
using System.Numerics;
using Hexa.NET.GLFW;
using Hexa.NET.ImGui;
using Hexa.NET.ImGui.Backends.GLFW;
using Hexa.NET.ImGui.Backends.OpenGL3;
using Hexa.NET.ImGui.Utilities;
using Hexa.NET.OpenGL;
using HexaGen.Runtime;
using System.Runtime.CompilerServices;
using GLFWmonitorPtr = Hexa.NET.GLFW.GLFWmonitorPtr;
using GLFWwindowPtr = Hexa.NET.GLFW.GLFWwindowPtr;

unsafe {
    NativeCallback<GLFWerrorfun> error = new(static (errorCode, desciption) =>
    {
        Console.WriteLine(Utils.DecodeStringUTF8(desciption));
    });
    GLFW.SetErrorCallback(error);
}

GLFW.Init();
string glslVersion = "#version 150";
GLFW.WindowHint(GLFW.GLFW_CONTEXT_VERSION_MAJOR, 3);
GLFW.WindowHint(GLFW.GLFW_CONTEXT_VERSION_MINOR, 2);
GLFW.WindowHint(GLFW.GLFW_OPENGL_PROFILE, GLFW.GLFW_OPENGL_CORE_PROFILE);  // 3.2+ only

var mon = GLFW.GetPrimaryMonitor();
float mainScale = ImGuiImplGLFW.GetContentScaleForMonitor(Unsafe.BitCast<GLFWmonitorPtr, Hexa.NET.ImGui.Backends.GLFW.GLFWmonitorPtr>(mon));
GLFWwindowPtr window = GLFW.CreateWindow((int)(1280 * mainScale), (int)(800 * mainScale), "Iterator Animator", null, null);
if (window.IsNull)
{
    Console.WriteLine("Failed to create GLFW window.");
    GLFW.Terminate();
    return;
}

GLFW.MakeContextCurrent(window);

var guiContext = ImGui.CreateContext();
ImGui.SetCurrentContext(guiContext);

// Setup ImGui config.
var io = ImGui.GetIO();
io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;     // Enable Keyboard Controls
io.ConfigFlags |= ImGuiConfigFlags.NavEnableGamepad;      // Enable Gamepad Controls
io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;         // Enable Docking

ImGui.StyleColorsDark();
var style = ImGui.GetStyle();
style.ScaleAllSizes(mainScale);
style.FontScaleDpi = mainScale;
io.ConfigDpiScaleFonts = true;
io.ConfigDpiScaleViewports = true;

if ((io.ConfigFlags & ImGuiConfigFlags.ViewportsEnable) != 0)
{
    style.WindowRounding = 0.0f;
    style.Colors[(int)ImGuiCol.WindowBg].W = 1.0f;
}

ImGuiImplGLFW.SetCurrentContext(guiContext);

if (!ImGuiImplGLFW.InitForOpenGL(Unsafe.BitCast<GLFWwindowPtr, Hexa.NET.ImGui.Backends.GLFW.GLFWwindowPtr>(window), true))
{
    Console.WriteLine("Failed to init ImGui Impl GLFW");
    GLFW.Terminate();
    return;
}

ImGuiImplOpenGL3.SetCurrentContext(guiContext);
if (!ImGuiImplOpenGL3.Init(glslVersion))
{
    Console.WriteLine("Failed to init ImGui Impl OpenGL3");
    GLFW.Terminate();
    return;
}

GL GL = new(new BindingsContext(window));
// Persistent data
bool demoWindow = false;
bool unsaved = false;
string filePath = "";
bool fileOpen = false;
// Main loop
Exception? lastErr = null;
bool running = true;
bool? confirmPopupResult = null;
string confirmPopupText = "";
while (running) {
    // Poll for and process events
    GLFW.PollEvents();

    if (GLFW.GetWindowAttrib(window, GLFW.GLFW_ICONIFIED) != 0)
    {
        ImGuiImplGLFW.Sleep(10);
        continue;
    }

    GLFW.MakeContextCurrent(window);
    GL.ClearColor(1, 0.8f, 0.75f, 1);
    GL.Clear(GLClearBufferMask.ColorBufferBit);

    ImGuiImplOpenGL3.NewFrame();
    ImGuiImplGLFW.NewFrame();
    ImGui.NewFrame();
    
    // UI code here
    try {
        bool openFileDialog = false;
        if (ImGui.BeginMainMenuBar()) {
            if (ImGui.BeginMenu("File")) {
                if (ImGui.MenuItem("New", "Ctrl+N"));
                if (ImGui.MenuItem("Open", "Ctrl+O")) openFileDialog = true;
                if (filePath == "") ImGui.BeginDisabled();
                if (ImGui.MenuItem("Save", "Ctrl+S"));
                if (filePath == "") ImGui.EndDisabled();
                if (!fileOpen) ImGui.BeginDisabled();
                if (ImGui.MenuItem("Save as...", "Ctrl+Shift+S"));
                if (!fileOpen) ImGui.EndDisabled();
                ImGui.Separator();
                if (ImGui.MenuItem("Quit", "Alt+F4")) GLFW.SetWindowShouldClose(window, 1);
                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu("Epic testing")) {
                if (ImGui.MenuItem("Demo window")) demoWindow = true;
                ImGui.Checkbox("Unsaved", ref unsaved);
                ImGui.EndMenu();
            }
            if (unsaved) ImGui.TextColored(new Vector4(1f, 1f, 0f, 1f), "Unsaved");
            ImGui.EndMainMenuBar();
        }
        if (openFileDialog) ImGui.OpenPopup("Open file");

        ImGui.DockSpaceOverViewport();
        if (ImGui.BeginPopupModal("Open file")) {
            ImGui.TextDisabled("I don't have the time nor motivation to do a proper file picker");
            ImGui.InputText("File path", ref filePath, 1024);
            if (filePath == "") ImGui.BeginDisabled();
            if (ImGui.Button("OK")) ImGui.CloseCurrentPopup();
            if (filePath == "") ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button("Cancel")) {
                filePath = "";
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }
        if (demoWindow) ImGui.ShowDemoWindow(ref demoWindow);
    } catch (Exception e) {
        lastErr = e;
        ImGui.OpenPopup("Error");
    }
    
    if (lastErr != null && ImGui.BeginPopupModal("Error")) {
        ImGui.Text(lastErr.GetType().Name);
        ImGui.Text(lastErr.Message);
        ImGui.TextDisabled("The app must close");
        if (ImGui.Button("Okay")) {
            ImGui.CloseCurrentPopup();
            GLFW.SetWindowShouldClose(window, 1);
        }
        ImGui.EndPopup();
    }

    if (ImGui.BeginPopupModal("Confirm", ImGuiWindowFlags.NoResize)) {
        ImGui.TextColored(new Vector4(1f, 1f, 0f, 1f), "!");
        ImGui.SameLine();
        ImGui.Text(confirmPopupText);
        if (ImGui.Button("Yes")) {
            ImGui.CloseCurrentPopup();
            confirmPopupResult = true;
        }
        ImGui.SameLine();
        if (ImGui.Button("No")) {
            ImGui.CloseCurrentPopup();
            confirmPopupResult = false;
        }
        ImGui.EndPopup();
    }
    if (GLFW.WindowShouldClose(window) != 0) {
        if (unsaved) {
            confirmPopupText = "You have unsaved changes.\nAre you sure you want to exit?";
            ImGui.OpenPopup("Confirm");
        }
        if (confirmPopupResult == false) {
            GLFW.SetWindowShouldClose(window, 0);
            confirmPopupResult = null;
        } else if (confirmPopupResult == true) {
            running = false;
            confirmPopupResult = null;
        }
    }

    // UI code end
    
    ImGui.Render();

    GLFW.MakeContextCurrent(window);
    ImGuiImplOpenGL3.RenderDrawData(ImGui.GetDrawData());

    if ((io.ConfigFlags & ImGuiConfigFlags.ViewportsEnable) != 0)
    {
        ImGui.UpdatePlatformWindows();
        ImGui.RenderPlatformWindowsDefault();
    }

    GLFW.MakeContextCurrent(window);

    // Swap front and back buffers (double buffering)
    GLFW.SwapBuffers(window);
}

ImGuiImplOpenGL3.Shutdown();
ImGuiImplOpenGL3.SetCurrentContext(null);
ImGuiImplGLFW.Shutdown();
ImGuiImplGLFW.SetCurrentContext(null);
ImGui.DestroyContext();
GL.Dispose();

// Clean up and terminate GLFW
GLFW.DestroyWindow(window);
GLFW.Terminate();
return;

void Save() {
    
}

void Open() {
    
}

internal unsafe class BindingsContext(GLFWwindowPtr window) : IGLContext {
    public nint Handle => (nint)window.Handle;

    public bool IsCurrent => GLFW.GetCurrentContext() == window;

    public void Dispose()
    {
    }

    public nint GetProcAddress(string procName)
    {
        return (nint)GLFW.GetProcAddress(procName);
    }

    public bool IsExtensionSupported(string extensionName)
    {
        return GLFW.ExtensionSupported(extensionName) != 0;
    }

    public void MakeCurrent()
    {
        GLFW.MakeContextCurrent(window);
    }

    public void SwapBuffers()
    {
        GLFW.SwapBuffers(window);
    }

    public void SwapInterval(int interval)
    {
        GLFW.SwapInterval(interval);
    }

    public bool TryGetProcAddress(string procName, out nint procAddress)
    {
        procAddress = (nint)GLFW.GetProcAddress(procName);
        return procAddress != 0;
    }
}