# Thoughts on Recursion

## Manual recursion vs Automated vs Stack or Queue

### Manual recursion

#### Pros of Manual recursion

This is good.

* Full control over Authorization for files.
* Robus can use try catch to skip certain folders without stopping the rest.
* We can count, implement logic for skip certain parts and etc.
* Easier to implement advanced filtering

#### Cons of Manual recursion

* More code
* Testing is harder
* Stack overflow risk

#### Code example for manual ish

```c#
public void WalkDirectory(string path)
{
    try 
    {
        // 1. Gjør noe med filene i denne mappen
        foreach (string fil in Directory.GetFiles(path))
        {
            // check file if exists or not. 
            // Index or update
        }

        // 2. Find subfolders and dive in
        foreach (string undermappe in Directory.GetDirectories(path))
        {
            WalkDirectory(undermappe); // Recursion call
        }
    }
    catch (UnauthorizedAccessException)
    {
        // Here we can skip folders maybe add it to db with not processed or something
        Console.WriteLine("No access: " + path); // Should log not print
    }
}
```

### Automated

This is easy

#### Pros of Automated

* Minimal code
* Simple to read and understand
* EnumerateFiles is quick as f**k boiii! atleast in newer systems
* EnumerateFiles lets us start the process on files while they are still being enumerated and checked (this is a nice part)

#### Cons of Automated

* All or nothing - Crashes if we don't have access to one file
* Low to no control - Can't exclude certain parts or filter all that well

#### Code example for automated ish

```c#
using System.IO;

string path = rootpath;

// Use SearchOption.AllDirectories for automatic recirsion
var filer = Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories);

foreach (string fil in filer)
{
    // check if exists.
    // add or update if needed
}

```

### Stack or Queue

This is best, best of both worlds here. With autotraversing. Can still have exception handling and stuff.

#### Pros of Stack or Queue

* Security no stack overflow
* Memory no extreme use of memory
* Can still do exclusion and filtering
* We can use Directory.EnumerateDirectiories for memory

#### Cons of Stack or Queue

* Complexity (Not very complex I think. But still more complex)

#### Code example for stack ish

```c#
using System;
using System.Collections.Generic;
using System.IO;

public void WalkDirectoryIterative(string rootPath)
{
    // We can use a stack to keep control over directories to check. 
    Stack<string> stack = new Stack<string>();
    stack.Push(rootPath);

    var targetExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) 
    { 
        ".pdf", ".docx", ".txt", ".md" 
    };

    while (stack.Count > 0)
    {
        string currentDir = stack.Pop();


        try
        {
            // 1. Process files in current directory
            foreach (string file in Directory.EnumerateFiles(currentDir))
            {
                // Do stuffs
                string ext = Path.GetExtension(file);
                if (targetExtensions.Contains(ext))
                {
                    // do indexing
                    IndexFile(file); 
                }

            }

            // 2. Add sub-dirs to stack
            foreach (string subDir in Directory.EnumerateDirectories(currentDir))
            {
                stack.Push(subDir);
            }
        }
        catch (UnauthorizedAccessException)
        {
            // skip files we don't have access too
            
        }
        catch (DirectoryNotFoundException)
        {
            // Handle if a folder deletes while we are working on it or something else happens.
        }
    }
}

```
