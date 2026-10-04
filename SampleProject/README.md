# Using the allocator

* Make a copy of this directory
* Place the student bids in the file Student bids.xlsx
* Place the bids of the different courses in their own xlsx files
* Edit Courses.xlsx to specify what courses get TAs and how many
   * Name should be the same as the name of the XLSX file with its bids
   * Count is how many PMs to assign to this course
   * Column is the name of the column in Student bids.xlsx containing student bids for this course
   * Enabled should be TRUE; set it to FALSE if you want to temporarily disable allocations to this course (useful for tracking down conflicts between courses)
   * Comments is ignored; you can use it for notes to yourself
* If you haven't already, install clingo from https://potassco.org/clingo/
* Run the allocator and fill in the paths for this directory and the clingo executable
* Press Run in the allocator
   * If you have this open in an IDE, just run it
   * If running from the command line with the .NET SDK installed, use `dotnet run --project "PM Allocator"` and select either "maccatalyst-whatever" if you're on a mac or "windows-whatever" if you're on windows.
* Let it run until it prints a solution.  The result will be in the file Assignments.xlsx.
* If it runs for too long, press stop and it will write Assignments.xlsx with the best assignment it was able to find.

