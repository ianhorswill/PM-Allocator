# NUCS Peer Mentor allocator

This is the program used to match applicants to courses for the Peer Mentor program.  To use it, copy Sample Project to a fresh directory and follow the instructions in its readme.  The system is configured primarily through Excel spreadsheets containing:
* Student (applicant) bids on courses
* Instructor bids on applicants (one excel file per course)
* A Courses spreadsheet listing what courses to assign PMs to

The program works by transforming bids into a Answer Set Programming problem that tries to find the assignment that maximizes the sum of the student and faculty bids.  Ties are broken randomly.  The ASP problem is solved using the clingo solver.
