using TecOverblik;

var hjælper = new DatabaseHælper();                          // db hjælper
hjælper.SikrDatabase();                                      //opreter db hvis der er ik

var repo = new TecRepository(hjælper.BrugerConnectionString);   
new Menu(repo).Køre();                                       