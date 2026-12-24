// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Core.LifeCycle.InterProcess.FullTrust;
using Snap.Hutao.Remastered.Win32.System.Threading;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;

namespace HutaoIslandLauncher.Injection;

/// <summary>
/// One run of the FullTrust helper, which creates the suspended game, loads the module and resumes
/// the main thread. Unless <see cref="Resume"/> succeeded, disposing terminates the helper.
/// </summary>
internal sealed unsafe class FullTrustSession : IDisposable
{
    public const string ProcessName = "Snap.Hutao.Remastered.FullTrust";

    // Must match PrivateNamedPipe in the application and in the helper.
    public const string DefaultPipeName = "Snap.Hutao.Remastered.PrivateFullTrustNamedPipe";
    private const byte Version = 1;

    private readonly Process helper;
    private readonly NamedPipeClientStream pipe;
    private readonly StringBuilder output = new();
    private bool completed;

    private FullTrustSession(Process helper, string pipeName)
    {
        this.helper = helper;
        pipe = new(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.WriteThrough);
    }

    public static FullTrustSession Start(string helperPath, string pipeName = DefaultPipeName)
    {
        Process helper = new()
        {
            StartInfo = new()
            {
                FileName = helperPath,
                WorkingDirectory = Path.GetDirectoryName(helperPath),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            },
        };

        FullTrustSession session = new(helper, pipeName);
        try
        {
            helper.OutputDataReceived += session.OnOutput;
            helper.ErrorDataReceived += session.OnOutput;
            helper.Start();
            helper.BeginOutputReadLine();
            helper.BeginErrorReadLine();
            session.Connect();
            return session;
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }

    public int CreateSuspendedGame(string executablePath, string workingDirectory, string commandLine)
    {
        FullTrustProcessStartInfoRequest request = new()
        {
            ApplicationName = executablePath,
            CommandLine = commandLine,
            CreationFlags = PROCESS_CREATION_FLAGS.CREATE_SUSPENDED,
            CurrentDirectory = workingDirectory,
        };

        pipe.WritePacketWithJsonContent(Version, FullTrustPipePacketType.Request, FullTrustPipePacketCommand.Create, request);
        pipe.ReadPacket(out FullTrustPipePacketHeader header);
        EnsureResponse(in header, FullTrustPipePacketCommand.Create);

        pipe.WritePacket(Version, FullTrustPipePacketType.Request, FullTrustPipePacketCommand.StartProcess);
        return (int)ReadResult<FullTrustStartProcessResult>(FullTrustPipePacketCommand.StartProcess, "创建游戏进程失败").ProcessId;
    }

    public void LoadLibrary(string libraryPath)
    {
        FullTrustLoadLibraryRequest request = FullTrustLoadLibraryRequest.Create("Island", libraryPath);
        pipe.WritePacketWithJsonContent(Version, FullTrustPipePacketType.Request, FullTrustPipePacketCommand.LoadLibrary, request);
        ReadResult<FullTrustLoadLibraryResult>(FullTrustPipePacketCommand.LoadLibrary, "注入模块加载失败");
    }

    public void Resume()
    {
        pipe.WritePacket(Version, FullTrustPipePacketType.Request, FullTrustPipePacketCommand.ResumeMainThread);
        ReadResult<FullTrustResumeMainThreadResult>(FullTrustPipePacketCommand.ResumeMainThread, "恢复游戏主线程失败");
        completed = true;

        try
        {
            // The helper exits on its own after this packet.
            pipe.WritePacket(Version, FullTrustPipePacketType.SessionTermination, FullTrustPipePacketCommand.None);
        }
        catch (IOException)
        {
            // The game is already running; a helper that went away early does not matter.
            completed = false;
        }
    }

    public void Dispose()
    {
        pipe.Dispose();
        try
        {
            if (!completed || !helper.WaitForExit(3000))
            {
                helper.Kill();
                helper.WaitForExit(3000); // An immediate retry must not find this one
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            // Never started, or already gone.
        }

        helper.Dispose();
    }

    private static void EnsureResponse(ref readonly FullTrustPipePacketHeader header, FullTrustPipePacketCommand command)
    {
        if (header.Type is not FullTrustPipePacketType.Response || header.Command != command)
        {
            throw new LauncherException($"注入助手返回了意外的响应：{header.Type}/{header.Command}");
        }
    }

    private void Connect()
    {
        try
        {
            pipe.Connect(TimeSpan.FromSeconds(10));
        }
        catch (TimeoutException ex)
        {
            throw Failure("无法连接注入助手，它可能被安全软件拦截", null, ex);
        }

        uint serverProcessId;
        if (GetNamedPipeServerProcessId(pipe.SafePipeHandle.DangerousGetHandle(), &serverProcessId) is 0 || serverProcessId != (uint)helper.Id)
        {
            throw new LauncherException("注入管道被其他进程占用，请关闭其他正在启动游戏的胡桃程序后重试。");
        }
    }

    private T ReadResult<T>(FullTrustPipePacketCommand command, string failureMessage)
        where T : FullTrustResult
    {
        pipe.ReadPacket(out FullTrustPipePacketHeader header, out T? result);
        EnsureResponse(in header, command);
        return result is { Succeeded: true } ? result : throw Failure(failureMessage, result?.ErrorMessage);
    }

    private LauncherException Failure(string message, string? detail, Exception? inner = null)
    {
        lock (output)
        {
            return new($"{message}。{detail}\n{output}".TrimEnd(), inner);
        }
    }

    private void OnOutput(object sender, DataReceivedEventArgs e)
    {
        lock (output)
        {
            output.AppendLine(e.Data);
        }
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern int GetNamedPipeServerProcessId(nint pipe, uint* serverProcessId);
}
