# Practice File Sort

## Console Usage

### File Format

Each line in the file follows the format:

```
<positive integer>. <string>
```

Example:
```
415. Apple
30432. Something something something
1. Apple
32. Cherry is the best
2. Banana is yellow
```

Both the numeric and string parts may repeat across lines. The file generator produces files in this format.

### Generate Test File

Create a test file with specified size:

```
Practice.FileSort.Console.exe generate|g <file_path> <size_value> <size_unit>
```

**Parameters:**
- `file_path`: Output file path
- `size_value`: Numeric size value (must be positive)
- `size_unit`: Size unit - `B`, `KB`, `MB`, `GB`

### Sort File

Sort an existing file:

```
Practice.FileSort.Console.exe sort|s <input_file_path> <output_file_path>
```

**Parameters:**
- `input_file_path`: Path to the input file to sort
- `output_file_path`: Path where the sorted file will be written

The console app uses `MemoryAdaptiveSorting` by default, which selects between in-memory and external merge sort at runtime based on available RAM.

## File Generation Algorithm

The generator uses a pre-generated pool of 1000+ unique words from the Bogus library. Each line gets a random number in the range 1–10000 and a text part made of random words from the pool, bounded to a fixed maximum length. The small pool size makes string part collisions very likely. Generation stops when the target file size is reached.

## Sorting Algorithms

| Algorithm                        | Description                                                                                                  |
|----------------------------------|--------------------------------------------------------------------------------------------------------------|
| `SimpleSorting`                  | Baseline in-memory sort using LINQ.                                                                          |
| `InMemorySorting`                | Single-threaded in-memory sort.                                                                              |
| `InMemoryParallelSorting`        | Multi-threaded in-memory sort that exploits all available CPU cores.                                         |
| `ExternalMergeSorting`           | External merge sort for files that exceed available memory. Splits into sorted chunks, merges in passes.     |
| `ConcurrentExternalMergeSorting` | External merge sort with overlapping read, sort, and write stages and a higher merge fanout.                 |
| `FileSizeAdaptiveSorting`        | Selects between in-memory and external merge sort based on input file size against a configurable threshold. |
| `MemoryAdaptiveSorting`          | Selects between in-memory and external merge sort based on available physical memory at sort time.           |

## Benchmarks results

> Benchmarked on Intel Core i7-13700HX, 64 GB 4800 MHz RAM, fast NVMe storage. Results may differ significantly on other hardware.

### File generation

| Method       | FileSize      | Mean              | Error           | StdDev          | Allocated      |
|------------- |-------------- |------------------:|----------------:|----------------:|---------------:|
| GenerateFile | 10&nbsp;MB    |     17.08&nbsp;ms |   0.338&nbsp;ms |   0.451&nbsp;ms |   1.01&nbsp;MB |
| GenerateFile | 50&nbsp;MB    |     78.27&nbsp;ms |   0.905&nbsp;ms |   0.846&nbsp;ms |   1.01&nbsp;MB |
| GenerateFile | 100&nbsp;MB   |    154.50&nbsp;ms |   1.146&nbsp;ms |   0.957&nbsp;ms |   1.01&nbsp;MB |
| GenerateFile | 1&nbsp;GB     |      1.596&nbsp;s |  30.915&nbsp;ms |  30.362&nbsp;ms |   1.01&nbsp;MB |
| GenerateFile | 10&nbsp;GB    |     17.414&nbsp;s | 300.045&nbsp;ms | 449.094&nbsp;ms |   1.01&nbsp;MB |


### File sorting

There are two winners of this competition.
InMemoryParallelSorting is the fastest, but obviously can't handle huge files.
ConcurrentExternalMergeSorting is still pretty fast, slower than in-memory sorting, but allocates less memory for bigger files and can handle huge files.

#### 100&nbsp;MB
| Method   | SortingImplementation            | Mean         | Error         | StdDev        | Gen0         | Gen1         | Gen2       | Allocated     |
|--------- |--------------------------------- |-------------:|--------------:|--------------:|-------------:|-------------:|-----------:|--------------:|
| SortFile | `SimpleSorting`                  | 3.141&nbsp;s | 0.0579&nbsp;s | 0.0257&nbsp;s |   34000.0000 |   33000.0000 |  6000.0000 | 735.8&nbsp;MB |
| SortFile | `InMemorySorting`                | 1.972&nbsp;s | 0.0351&nbsp;s | 0.0184&nbsp;s |   33000.0000 |   32000.0000 |  6000.0000 | 661.5&nbsp;MB |
| SortFile | `InMemoryParallelSorting`        | 1.428&nbsp;s | 0.0252&nbsp;s | 0.0150&nbsp;s |   33000.0000 |   32000.0000 |  6000.0000 | 716.5&nbsp;MB |
| SortFile | `ExternalMergeSorting`           | 2.197&nbsp;s | 0.0377&nbsp;s | 0.0224&nbsp;s |   25000.0000 |   21000.0000 |  4000.0000 | 513.7&nbsp;MB |
| SortFile | `ConcurrentExternalMergeSorting` | 2.309&nbsp;s | 0.0397&nbsp;s | 0.0425&nbsp;s |   25000.0000 |   21000.0000 |  4000.0000 | 411.8&nbsp;MB |

#### 1 GB
| Method   | SortingImplementation            | Mean         | Error         | StdDev        | Gen0         | Gen1         | Gen2       | Allocated     |
|:---------|:---------------------------------|-------------:|--------------:|--------------:|-------------:|-------------:|-----------:|--------------:|
| SortFile | `InMemorySorting`                | 28.03&nbsp;s |  1.299&nbsp;s |  1.944&nbsp;s |  284000.0000 |  283000.0000 |  2000.0000 |  5.03&nbsp;GB |
| SortFile | `InMemoryParallelSorting`        | 17.22&nbsp;s |  0.431&nbsp;s |  0.632&nbsp;s |  283000.0000 |  282000.0000 |  1000.0000 |  5.78&nbsp;GB |
| SortFile | `ExternalMergeSorting`           | 28.79&nbsp;s |  0.522&nbsp;s |  0.345&nbsp;s |  520000.0000 |  197000.0000 | 27000.0000 |  7.41&nbsp;GB |
| SortFile | `ConcurrentExternalMergeSorting` | 14.36&nbsp;s |  0.258&nbsp;s |  0.202&nbsp;s |  377000.0000 |  179000.0000 |  8000.0000 |  6.29&nbsp;GB |

#### 10 GB
| Method   | SortingImplementation            | Mean         | Error         | StdDev        | Gen0         | Gen1         | Gen2       | Allocated     |
|--------- |--------------------------------- |-------------:|--------------:|--------------:|-------------:|-------------:|-----------:|--------------:|
| SortFile | `InMemoryParallelSorting`        | 2.922&nbsp;m | 0.0512&nbsp;m | 0.0183&nbsp;m | 2830000.0000 | 2829000.0000 |  2000.0000 |  64.3&nbsp;GB |
| SortFile | `ConcurrentExternalMergeSorting` | 3.103&nbsp;m | 0.0407&nbsp;m | 0.0269&nbsp;m | 5216000.0000 | 1746000.0000 | 30000.0000 | 84.46&nbsp;GB |

## Trade-offs and assumptions

There are some edge cases that were ignored, and some assumptions that allowed to simplify the implementation.

I assumed that the string part of every line is no more than 64 characters. It is not critical, but the value is hardcoded in several places, and some buffers have values with the expectation that the line would not be too long.

While the input file is validated (checks that it exists, that we have permissions to read it, there is enough free space to process the file, etc.) the lines themselves are not validated. We assume that the input file will have properly formatted lines - if not, the sorting will fail without any proper error in the middle of the process.

Not all the edge cases are covered with tests. I didn't even check the coverage or do some mutation testing or other kinds of fancy stuff - I think it would be overkill.

Some of the values could have been made configurable or dynamic.

Here and there there are duplications - same or nearly the same methods that could have been extracted to base classes.
