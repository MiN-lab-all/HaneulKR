using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace WordBridge;

internal sealed class FileTranslationMemory : ITranslationMemory
{
    readonly string file;
    internal FileTranslationMemory(string folder,string fileName) => file=Path.Combine(folder,fileName);

    public Dictionary<string,string> Load(CancellationToken token)
    {
        var result=new Dictionary<string,string>(StringComparer.Ordinal);
        if(!File.Exists(file))return result;
        foreach(var line in File.ReadLines(file)){
            token.ThrowIfCancellationRequested();
            if(line.Length is 0 or >32768)continue;
            try {
                var row=JsonSerializer.Deserialize<string[]>(line);
                if(row?.Length==2 && row[0]?.Length==64 && row[1]!=null)result[row[0]]=row[1];
            }catch(JsonException){ /* A crash during the last line need not invalidate earlier rows. */ }
        }
        return result;
    }

    public ITranslationJournal Append() => new Journal(file);

    sealed class Journal : ITranslationJournal
    {
        readonly StreamWriter writer;
        internal Journal(string path)
        {
            writer=new StreamWriter(new FileStream(path,FileMode.Append,FileAccess.Write,FileShare.Read),new UTF8Encoding(false));
            writer.WriteLine();
        }
        public void Record(string id,string acceptedOrEmpty) => writer.WriteLine(JsonSerializer.Serialize(new[]{id,acceptedOrEmpty}));
        public void Flush()=>writer.Flush();
        public void Dispose()=>writer.Dispose();
    }
}

internal sealed class SessionFiles : ISessionFiles
{
    readonly string folder;
    readonly Action<string> warn;
    readonly CancellationToken cancellation;
    internal SessionFiles(string folder,Action<string> warn,CancellationToken cancellation=default)
    {
        this.folder=folder;this.warn=warn;this.cancellation=cancellation;
        try{Directory.CreateDirectory(folder);}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException){
            warn("Translation folder is unavailable. Continuing without persistence.");
        }
    }
    public Dictionary<string,string> Read(string name)
    {
        try {
            var path=Path.Combine(folder,name);
            if(File.Exists(path))return JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(path))??new();
        }catch(Exception){warn("Invalid local file skipped: "+name);}
        return new();
    }
    // Reading progress may briefly prevent a rename on Windows even if the
    // reader enabled shared deletion. Keep the previous complete document
    // visible. All writes, retries and waits occur on the background session.
    static readonly int[] WaitMs={1,1,2,3,4,6,8,12,16,20,24,30,36,40};
    public void Write(string name,object value)
    {
        if(cancellation.IsCancellationRequested)return;
        string pending=null;
        try {
            var file=Path.Combine(folder,name);
            pending=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            File.WriteAllText(pending,JsonSerializer.Serialize(value));
            for(int i=0;;i++){
                try {
                    if(cancellation.IsCancellationRequested)return;
                    File.Move(pending,file,true);
                    pending=null;
                    return;
                }catch(Exception e) when(i<WaitMs.Length && (e is IOException or UnauthorizedAccessException) &&
                    File.Exists(file) && File.Exists(pending)){
                    if(cancellation.WaitHandle.WaitOne(WaitMs[i]))return;
                }
            }
        }catch(Exception){warn("Could not write local file: "+name);}
        finally {
            if(pending!=null){
                try{File.Delete(pending);}
                catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Security.SecurityException){}
            }
        }
    }
}
