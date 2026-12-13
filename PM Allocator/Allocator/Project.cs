using ClosedXML.Excel;
using System.Diagnostics;

namespace PM_Allocator.Allocator
{
    public class Project
    {
        /// <summary>
        /// The project being worked on
        /// </summary>
        public static Project? Current;

        #region Global project configuration constants
        /// <summary>
        /// Lines printed by the clingo program that start with this start are models it's generated.
        /// </summary>
        private const string ModelPrefix = "assign(";

        /// <summary>
        /// Default name for the applicant bid file
        /// </summary>
        private const string defaultApplicantBitFile = "applicant_bids.xlsx";
        /// <summary>
        /// Default name of file to write results into
        /// </summary>
        private const string DefaultOutputFile = "Assignments.xlsx";

        /// <summary>
        /// Default name for the temp file that holds the ASP code for the solver and bids.  This will be stored in the project folder.
        /// </summary>
        private const string DefaultAspFile = "assignment_data.lp";

        // Default names for columns in the courses file

        /// <summary>
        /// Default name for the column of the courses file that holds the name of the course
        /// </summary>
        private const string DefaultCourseNameColumn = "Name";
        /// <summary>
        /// Default name for the column of the courses file that holds the number of PMs assigned to the course
        /// </summary>
        private const string DefaultCourseCountColumn = "Count";
        /// <summary>
        /// Default name for the column of the courses file that holds the name of the course's bid file
        /// </summary>
        private const string DefaultBidFileColumn = "File";
        /// <summary>
        /// Default name for the column of the courses file that holds the name of the column within the applicant bids file with the bid on this specific course
        /// </summary>
        private const string DefaultApplicantBidColumn = "ApplicantBidColumn";
        #endregion

        #region Configuration variables for the project
        /// <summary>
        /// Folder containing the project's files.
        /// Specified through the GUI
        /// </summary>
        public string Directory;
        /// <summary>
        /// Configuration read from config.json in the project directory above
        /// </summary>
        public ProjectConfig Config;
        /// <summary>
        /// Column in bid sheets that uniquely identifies an applicant
        /// Specified in config.json
        /// </summary>
        public string IDColumn => Config.IDColumn;
        /// <summary>
        /// Column in per-course bid sheets that contains the instructor's bid on the applicant
        /// Specified in config.json
        /// </summary>
        public string InstructorBidColumn => Config.InstructorBidColumn;
        /// <summary>
        /// Contains information about where to find information about courses
        /// Loaded from config.json
        /// </summary>
        public CoursesFileConfig CoursesConfig => Config.CoursesConfig;
        /// <summary>
        /// Name of the spreadsheet within the project directory that contains the courses to be allocated TAs
        /// Specified within the "coursesConfig" field of the config.json file.
        /// </summary>
        public string CoursesPath => CoursesConfig.Path;
        /// <summary>
        /// Name of the column in courses spreadsheet that contains the course's name
        /// Specified within the "coursesConfig" field of the config.json file.
        /// </summary>
        public string CourseNameColumn => CoursesConfig.NameColumn??DefaultCourseNameColumn;
        /// <summary>
        /// Name of the column in courses spreadsheet that contains the number of applicants to assign to the course
        /// Specified within the "coursesConfig" field of the config.json file.
        /// </summary>
        public string CourseCountColumn => CoursesConfig.CountColumn??DefaultCourseCountColumn;
        /// <summary>
        /// Name of the column in courses spreadsheet that contains the name of the course's bid file
        /// Specified within the "coursesConfig" field of the config.json file.
        /// </summary>
        public string BidFileColumn => CoursesConfig.CountColumn ?? DefaultBidFileColumn;
        /// <summary>
        /// Name of the column in the applicants' bid spreadsheet that contains the applicant bids for this course
        /// Specified within the "coursesConfig" field of the config.json file.
        /// </summary>
        public string ApplicantBidColumn => CoursesConfig.ApplicantBidColumn ?? DefaultApplicantBidColumn;

        /// <summary>
        /// Name of the temp file to place the ASP-encoding of the bids into.
        /// Specified in config.json
        /// </summary>
        public string AspFile => FilePath(Config.ASPFile??DefaultAspFile);
        #endregion

        /// <summary>
        /// Gives a path to the specified file within the project directory.
        /// </summary>
        /// <param name="localPath">File name or relative path of the file</param>
        /// <returns>Absolute path of  the file</returns>
        public string FilePath(string localPath) => Path.Combine(Directory, localPath);

        public int CellContentsAsBid(object? contents) => contents switch
        {
            int i => i,
            float f => (int)f,
            double d => (int)d,
            string s when int.TryParse(s, out var i) => i,
            _ => 0
        };

        public int ApplicantBidOnCourse(string applicantID, Course c) => CellContentsAsBid(ApplicantsById[applicantID].GetValueOrDefault(c.ApplicantBidColumn));

        /// <summary>
        /// All the applicants.
        /// Loaded from the applicant bids spreadsheet.
        /// </summary>
        public List<Dictionary<string, object?>> Applicants = new();

        public Dictionary<string, Dictionary<string, object?>> ApplicantsById = new();

        public int Contention(string id) => ApplicantBidders[id].Count;

        public Dictionary<string, List<Course>> ApplicantBidders = new();

        /// <summary>
        /// All the courses.
        /// Most of this information is loaded from the courses spreadsheet.
        /// But it also contains the faculty bids for each course, which each have their own spreadsheet.
        /// </summary>
        public List<Course> Courses = new();

        /// <summary>
        /// List of all potential matches, used to make the graph visualization
        /// </summary>
        private List<(Course course, string applicant)> potentialMatches = new();

        /// <summary>
        /// Make a new project whose information is found in the specified directory.
        /// This directory MUST have a config.json file.
        /// </summary>
        /// <param name="directory"></param>
        public Project(string directory)
        {
            Directory = directory;
            Config = ProjectConfig.ReadFromJson(FilePath("config.json"));
        }

        /// <summary>
        /// Attempt to set the Project.Current to the specified folder
        /// </summary>
        /// <param name="folderPath">Path to folder</param>
        /// <returns>Null on success or Exception object if there was an error (e.g. folder doesn't exist)</returns>
        public static Exception? SetProject(string folderPath)
        {
            try
            {
                Current = new Project(folderPath);
            }
            catch (Exception e)
            {
                return e;
            }

            return null;
        }

        /// <summary>
        /// Load all the spreadsheets and build the data structures for the project.
        /// </summary>
        public async Task LoadProject()
        {
            // Load the applications
            var applicantPath = FilePath(Config.ApplicantBidFile ?? defaultApplicantBitFile);
            await MainPage.AddOutput($"Loading {applicantPath}");
            var applicants = ExcelIo.ToRowDictionaries(applicantPath);
            if (applicants.Count == 0)
                throw new Exception($"Applicant file {Config.ApplicantBidFile ?? defaultApplicantBitFile} is empty");
                
            for (var i = 0; i < applicants.Count; i++)
            {
                var a = applicants[i];
                var rowNumber = i + 2;
                MakeApplicant(a, rowNumber);
            }
            var firstApplicant = applicants[0];

            // Load courses
            var coursesPath = FilePath(CoursesPath);
            await MainPage.AddOutput($"Loading {coursesPath}");
            var courseConfigs = ExcelIo.ToRowDictionaries(coursesPath);
            if (courseConfigs.Count == 0)
                throw new Exception($"Courses file {CoursesPath} is empty");

            for (var i = 0; i < courseConfigs.Count; i++)
            {
                var c = courseConfigs[i];
                var rowNumber = i + 2;
                await MakeCourse(c, rowNumber, firstApplicant);
            }

            WriteVisualizations();
        }

        private void WriteVisualizations()
        {
            var dir = FilePath("Visualizations");
            if (!System.IO.Directory.Exists(dir))
                System.IO.Directory.CreateDirectory(dir);

            var newFiles = new HashSet<string>();
            var hotSpotFile = Path.Combine(dir, "Hot spots.dot");
            WriteHotSpotVisualization(hotSpotFile);
            newFiles.Add(hotSpotFile);

            foreach (var course in Courses)
            {
                var file = Path.Combine(dir, $"{course.Name}_contention.dot");
                WriteCourseContentionVisualization(course, file);
                newFiles.Add(file);
            }

            // Clean up files left over from previous runs
            foreach (var file in System.IO.Directory.GetFiles(dir))
                if (!newFiles.Contains(file))
                    File.Delete(file);
        }

        private void WriteHotSpotVisualization(string path)
        {
            using var writer = new StreamWriter(path);
            var coursesInContention = new HashSet<Course>();
            writer.WriteLine("graph G {");
            writer.WriteLine("   layout=neato;");
            writer.WriteLine("   overlap=false;");
            foreach (var (course, applicant) in potentialMatches)
            {
                if (course.SafetyMargin < 3 && Contention(applicant) > 1)
                {
                    writer.WriteLine($"\"{course.Name}\" -- \"{ApplicantNameForVisualization(applicant)}\";");
                    coursesInContention.Add(course);
                }
            }

            foreach (var c in coursesInContention)
            {
                var color = "green";
                if (c.SafetyMargin < 1.5)
                    color = "red";
                else if (c.SafetyMargin < 2)
                    color = "orange";
                writer.WriteLine($"\"{c.Name}\" [style=filled, color={color}];");
            }
            writer.WriteLine("}");
        }

        private void WriteCourseContentionVisualization(Course target, string path)
        {
            using var writer = new StreamWriter(path);
            var coursesInContention = new HashSet<Course>();
            var applicantsInContention = new List<string>();
            writer.WriteLine("graph G {");
            writer.WriteLine("   layout=neato;");
            writer.WriteLine("   overlap=false;");
            writer.WriteLine("   splines=true;");
            foreach (var applicant in target.ViableBids)
            foreach (var contendingCourse in ApplicantBidders[applicant])
            {
                writer.WriteLine($"\"{ApplicantNameForVisualization(applicant)}\" -- \"{contendingCourse.Name}\";");
                coursesInContention.Add(contendingCourse);
            }

            foreach (var c in coursesInContention)
            {
                var color = "green";
                if (c.SafetyMargin < 1.5)
                    color = "red";
                else if (c.SafetyMargin < 2)
                    color = "orange";
                writer.WriteLine($"\"{c.Name}\" [style=filled, color={color}];");
            }
            writer.WriteLine("}");
        }

        private string? ApplicantNameForVisualization(string applicant) =>
            Config.VisualizationIDColumn != null? ApplicantsById[applicant][Config.VisualizationIDColumn]!.ToString() : applicant;

        private void MakeApplicant(Dictionary<string, object?> a, int rowNumber)
        {
            if (!a.ContainsKey(IDColumn))
                throw new Exception($"Applicant in row {rowNumber} is missing ID column '{IDColumn}'.");
            if (a[IDColumn] is string id)
            {
                Applicants.Add(a);
                ApplicantsById[id] = a;
            }
            else
                throw new Exception($"Applicant in row {rowNumber}: ID column '{IDColumn}' should be a string, but is {a[IDColumn]}.");
        }

        private async Task MakeCourse(Dictionary<string, object?> c, int rowNumber, Dictionary<string, object?> sampleApplicant)
        {
            // I don't know why this is necessary, but the compiler complains if I don't do it.
            Debug.Assert(c != null, nameof(c) + " != null");
            if (!c.ContainsKey(CourseNameColumn))
                throw new Exception($"Course in row {rowNumber} is missing Name column '{CourseNameColumn}'.");
            var name = c[CourseNameColumn]!.ToString()!;

            // Skip no unallocated
            if (c.ContainsKey("Count") && c["Count"].Equals(0.0))
            {
                //await MainPage.AddOutput($"Skipping course {name} because it's TA allocation is zero.");
                return;
            }

            // Skip if disabled
            if (c.ContainsKey("Enabled") && c["Enabled"] is bool and false)
            {
                await MainPage.AddOutput($"Skipping course {name} because it's marked as disabled.");
                return;
            }

            // Determine how many PMs are allocated to this course
            if (!c.ContainsKey(CourseCountColumn))
                throw new Exception($"Course in row {rowNumber} is missing Count column '{CourseCountColumn}'.");
            var count = c[CourseCountColumn] switch
                                            {
                                                int cnt => cnt,
                                                double dcnt when dcnt % 1 == 0 => (int)dcnt,
                                                _ => throw new Exception(
                                                    $"Course in row {rowNumber}: Count column '{CourseCountColumn}' should be an integer, but is {c[CourseCountColumn]!.GetType().Name} {c[CourseCountColumn]!.ToString()}.")
                                            };

            // More sanity checking
            if (c.ContainsKey(BidFileColumn) && c[BidFileColumn] != null && c[BidFileColumn] is not string)
                throw new Exception($"Course in row {rowNumber}: Count column '{BidFileColumn}' should be a string, but is {c[BidFileColumn]!.GetType().Name} {c[BidFileColumn]}.");
            if (c.ContainsKey(ApplicantBidColumn) && c[ApplicantBidColumn] != null && c[ApplicantBidColumn] is not string)
                throw new Exception($"Course in row {rowNumber}: Count column '{ApplicantBidColumn}' should be a string, but is {c[ApplicantBidColumn]!.GetType().Name} {c[ApplicantBidColumn]}.");

            // Determine bid file name
            var defaultFile = $"{name}.xlsx";
            var bidFile = (string)(c.GetValueOrDefault(BidFileColumn, defaultFile) ?? defaultFile);
            var courseBidPath = FilePath(bidFile);

            // Load bid file
            await MainPage.AddOutput($"Loading {courseBidPath}");
            var courseBidFile = ExcelIo.ToRowDictionaries(courseBidPath);
            
            // Make course object
            var course = new Course(name, count,
                bidFile,
                (string)(c.GetValueOrDefault(ApplicantBidColumn, name) ?? name),
                courseBidFile);
            Courses.Add(course);

            // More sanity checking
            var firstBid = course.InstructorBids[0];
            if (!firstBid.ContainsKey(IDColumn))
                throw new Exception($"Bid file for course '{name}' does not include a '{IDColumn}' column");
            if (!firstBid.ContainsKey(InstructorBidColumn))
                throw new Exception($"Bid file for course '{name}' does not include a '{InstructorBidColumn}' column");

            if (!sampleApplicant.ContainsKey(course.ApplicantBidColumn))
                throw new Exception($"Applicant file does not include a '{course.ApplicantBidColumn}' column for course '{name}'");

            SanityCheckCourseBids(course);
        }

        private void SanityCheckCourseBids(Course course)
        {
            var totalBids = 0;
            var invalidBids = 0;
            foreach (var applicant in course.InstructorBids)
            {
                var bid = applicant[InstructorBidColumn] switch
                {
                    int i => i,
                    float f => (int)f,
                    double d => (int)d,
                    string s when int.TryParse(s, out var i) => i,
                    _ => 0
                };
                if (bid == 0)
                    continue;
                var id = applicant[IDColumn]?.ToString()!;
                if (!ApplicantsById.ContainsKey(id))
                    // Applicant was deleted by Anastasia
                    continue;
                var applicantBid = ApplicantBidOnCourse(id, course);
                if (applicantBid == 0)
                    invalidBids++;
                else
                {
                    potentialMatches.Add((course, id));
                    if (ApplicantBidders.ContainsKey(id))
                        ApplicantBidders[id].Add(course);
                    else
                        ApplicantBidders[id] = new List<Course>() { course };
                    course.ViableBids.Add(id);
                }
                totalBids++;
            }
            if (invalidBids > 0)
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                MainPage.AddWarning($"{course.Name}: {invalidBids} bids out of {totalBids} were for students who didn't bid on the course");
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        }

        #region Allocator
        /// <summary>
        /// Find the best assignment of applicants to classes based on bids
        /// </summary>
        public async Task Solve()
        {
            // Run clingo as a subprocess to run the AnsProlog code
            await MakeASPFile();

            // Run clingo as a subprocess to run the AnsProlog code
            var bestModel = await RunClingo();

            // Convert the result back into a spreadsheet
            await WriteResults(bestModel);
        }

        /// <summary>
        /// Convert data read from spreadsheets into assertions in AnsProlog.
        /// </summary>
        public async Task MakeASPFile()
        {
            var app = Courses.SelectMany(ApplicantBidAssertions);
            var inst = Courses.SelectMany(InstructorBidAssertions);
            var counts = Courses.Select(c => $"tas_required(\"{c.Name}\", {c.Count}).");
            await using Stream fileStream = await FileSystem.OpenAppPackageFileAsync("allocate.lp");
            using StreamReader reader = new StreamReader(fileStream);
            var solverCode = await reader.ReadToEndAsync();

            var code = app.Concat(inst).Concat(counts).Concat(solverCode.Split('\n')).ToArray();
            await File.WriteAllLinesAsync(AspFile, code);
        }

        private static string FormatStudentBid(string course, string applicant, int bid) => $"student_bid(\"{course}\", \"{applicant}\", {bid}).";

        public IEnumerable<string> ApplicantBidAssertions(Course c)
        {
            int count = 0;
            for (var index = 0; index < Applicants.Count; index++)
            {
                var a = Applicants[index];
                var id = (string)a[IDColumn]!;
                var bid = a[c.ApplicantBidColumn];
                switch (bid)
                {
                    case float:
                    case double:
                        var b = Convert.ToDouble(bid);
                        if (b == 0)
                            continue;
                        if (b % 1 == 0)
                        {
                            count++;
                            yield return FormatStudentBid(c.Name, id, (int)b);
                        }
                        else
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                            MainPage.AddWarning($"Applicant {a[IDColumn]} (row {index + 2}): bid for course {c.Name} bid a non-integer bid {bid}");
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                        break;

                    case int i:
                        if (i == 0)
                            continue;
                        count++;
                        yield return FormatStudentBid(c.Name, id, i);
                        break;

                    case string s when int.TryParse(s, out var i):
                        if (i == 0)
                            continue;
                        count++;
                        yield return FormatStudentBid(c.Name, id, i);
                        break;

                    case null:
                        break;

                    default:
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                        MainPage.AddWarning($"Applicant {a[IDColumn]} (row {index + 2}): bid for course {c.Name} should have been a number or blank, but was {bid.GetType().Name} '{bid}'");
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                        break;
                }
            }

            if (c.ViableBidCount < c.Count)
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                MainPage.AddWarning($"Course {c.Name} has fewer viable bids than slots!");
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
            else if (c.ViableBidCount < c.Count * 1.5f)
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                MainPage.AddWarning($"Course {c.Name} has fewer viable bids than ideal");
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        }

        private static string FormatInstructorBid(string course, string applicant, int bid) => $"faculty_bid(\"{course}\", \"{applicant}\", {bid}).";


        public IEnumerable<string> InstructorBidAssertions(Course c)
        {
            var count = 0;
            for (var index = 0; index < c.InstructorBids.Count; index++)
            {
                var a = c.InstructorBids[index];
                var id = (string)a[IDColumn]!;
                var bid = a[InstructorBidColumn];
                switch (bid)
                {
                    case float:
                    case double:
                        var b = Convert.ToDouble(bid);
                        if (b == 0)
                            continue;
                        if (b % 1 == 0)
                        {
                            count++;
                            yield return FormatInstructorBid(c.Name, id, (int)b);
                        }
                        else
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                            MainPage.AddWarning($"Instructor for course {c.Name} bid for bid a non-integer bid {bid} for applicant {a[IDColumn]} (row {index + 2})");
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                        break;

                    case int i:
                        if (i == 0)
                            continue;
                        count++;
                        yield return FormatInstructorBid(c.Name, id, i);
                        break;

                    case string s when int.TryParse(s, out var i):
                        if (i == 0)
                            continue;
                        count++;
                        yield return FormatInstructorBid(c.Name, id, i);
                        break;

                    case null:
                        break;

                    default:
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                        MainPage.AddWarning($"Faculty bid for course {c.Name} on applicant {a[IDColumn]} (row {index + 2}) should have been a number or blank, but was {bid.GetType().Name} '{bid}'");
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                        break;
                }
            }

            if (count < c.Count)
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                MainPage.AddWarning($"Course {c.Name} has fewer instructor bids than slots!");
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
            else if (count < c.Count * 2)
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                MainPage.AddWarning($"Course {c.Name} has fewer instructor bids than ideal");
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        }

        private Dictionary<string, string> ParseModel(IEnumerable<Term> model)
        {
            var d = new Dictionary<string, string>();
            foreach (Term term in model)
            {
                if (term.Functor != "assign")
                    throw new Exception($"Unknown functor in model {term.Functor}");
                if (term.Arguments.Length != 2)
                    throw new Exception($"Wrong argument count in assignment; expected 2, got {term.Arguments.Length}");
                d[term.Arguments[0]] = term.Arguments[1];
            }

            return d;
        }

        private async Task WriteResults(Dictionary<string, string>? bestModel)
        {
            if (bestModel == null)
            {
                await MainPage.AddOutput("No assignment found");
                return;
            }

            // Write result to screen
            await MainPage.AddOutput("Final assignment:");
            foreach (var a in bestModel)
            {
                await MainPage.AddOutput($"{a.Key}\t{a.Value}");
                ApplicantsById[a.Key]["Course"] = a.Value;
            }

            using var workbook = new XLWorkbook();
            ExcelIo.WriteWorksheet(Config.OutputColumns,
                bestModel.Select(pair => ApplicantsById[pair.Key]).ToList(), 
                "Assignments",
                workbook);
            ExcelIo.WriteWorksheet(Config.UnsuccessfulColumns,
                Applicants.Where(app  => !bestModel.ContainsKey((string)app[IDColumn]!)).ToList(),
                "Unsuccessful",
                workbook);
            workbook.SaveAs(FilePath(Config.OutputFile ?? DefaultOutputFile));
        }
        #endregion

        #region Managing Clingo process
        public string Clingo => MainPage.Clingo;
        public Process? ClingoProcess;

        public void KillClingo()
        {
            ClingoProcess?.Kill();
            ClingoProcess = null;
        }

        private async Task<Dictionary<string, string>?> RunClingo()
        {
            if (!File.Exists(Clingo))
                throw new FileNotFoundException($"Could not find the Clingo file {Clingo}");

            using var p = ClingoProcess = new Process() { 
                StartInfo = new ProcessStartInfo
                            {
                                FileName = Clingo,
                                ArgumentList = { "-n", "0", "-t", "10", AspFile },
                                RedirectStandardInput = true,
                                RedirectStandardOutput = true,
                                UseShellExecute = false,
                                CreateNoWindow = true
                            }
            };

            Dictionary<string, string>? bestModel = null;
            try
            {
                p.Start();

#pragma warning disable CA2024
                while (!p.HasExited || !p.StandardOutput.EndOfStream)
#pragma warning restore CA2024
                {
                    var t = await p.StandardOutput.ReadLineAsync();
                    if (t == null)
                        break;
                    if (t.StartsWith(ModelPrefix))
                        bestModel = ParseModel(TermParser.Parse(t));
                    else
                        await MainPage.AddOutput(t);
                }
            }
            catch (Exception e)
            {
                await MainPage.AddOutput($"Error running Clingo: {e.Message}");
            }
            finally
            {
                if (!p.HasExited)
                    p.Kill();
                ClingoProcess = null;
            }

            return bestModel;
        }
        #endregion
    }
}
