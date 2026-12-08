using CabinetInfirmier.XML;
namespace CabinetInfirmier;

class Program {
    static async Task Main(string[] args) {
        //validation des xml 
        Console.WriteLine("---cabinet.xml---");
        await XMLUtils.ValidateXmlFileAsync( "http://www.univ-grenoble-alpes.fr/l3miage/medical" , "./data/xsd/cabinet.xsd" , "./data/xml/cabinet.xml");

        Console.WriteLine("---actes.xml---");
        await XMLUtils.ValidateXmlFileAsync( "http://www.univ-grenoble-alpes.fr/l3miage/actes" , "./data/xsd/actes.xsd" , "./data/xml/actes.xml");

        Console.WriteLine("--- Alécole.xml ---");
        await XMLUtils.ValidateXmlFileAsync("", "./data/xsd/patient.xsd", "./data/xml/Alécole.xml");

        Console.WriteLine("--- Orouge.xml ---");
        await XMLUtils.ValidateXmlFileAsync("", "./data/xsd/patient.xsd", "./data/xml/Orouge.xml");

        Console.WriteLine("--- Pien.xml ---");
        await XMLUtils.ValidateXmlFileAsync("" , "./data/xsd/patient.xsd" , "./data/xml/Pien.xml");
        
        Console.WriteLine("--- Kapoëtla.xml ---");
        await XMLUtils.ValidateXmlFileAsync("" , "./data/xsd/patient.xsd" , "./data/xml/Kapoëtla.xml");
         // la transformation en xslt 
         Console.WriteLine("--- Transformation cabinet.xml -> cabinet.html ---");
         XMLUtils.XslTransform("./data/xml/cabinet.xml", "./data/xslt/cabinet.xsl", "./data/html/infirmiere_001.html", "001");
         XMLUtils.XslTransform("./data/xml/cabinet.xml", "./data/xslt/cabinet.xsl", "./data/html/infirmiere_002.html", "002");
         XMLUtils.XslTransform("./data/xml/cabinet.xml", "./data/xslt/cabinet.xsl", "./data/html/infirmiere_003.html", "003");
         
         //transformation des patients en c#
         Console.WriteLine("--- Transformation patients ---");
         XMLUtils.XslTransform("./data/xml/cabinet.xml", "./data/xslt/patient_xml.xsl", "./data/xml/Alécole.xml", "destinedName", "Alécole");
         XMLUtils.XslTransform("./data/xml/Alécole.xml", "./data/xslt/patient_html.xsl", "./data/html/Alécole.html", "destinedName", "Alécole");
        
         // ---------- XmlReader (poly 7.3.1) ----------
         Console.WriteLine("--- XmlReader : AnalyseGlobale ---");
         CabinetXMLReader.AnalyseGlobale("./data/xml/cabinet.xml");

         Console.WriteLine("--- XmlReader : tous les prénoms ---");
         foreach (String texte in CabinetXMLReader.GetTextes("./data/xml/cabinet.xml", "prénom"))
             Console.WriteLine(texte);

         Console.WriteLine("--- XmlReader : noms des infirmiers ---");
         foreach (String texte in CabinetXMLReader.GetTextes("./data/xml/cabinet.xml", "nom", "infirmier"))
             Console.WriteLine(texte);

         Console.WriteLine("Nombre d'actes différents : "
                           + CabinetXMLReader.CountActesDifferents("./data/xml/cabinet.xml"));
         
         // ---------- DOM : vérifications (poly 7.3.2) ----------
         Console.WriteLine("--- DOM : vérifications ---");
         CabinetDOM cabinetDOM = new CabinetDOM("./data/xml/cabinet.xml");
         Console.WriteLine("Nombre d'infirmiers : " + cabinetDOM.Count("infirmier"));
         Console.WriteLine("Nombre de patients : " + cabinetDOM.Count("patient"));
         Console.WriteLine("Adresse complète du cabinet : " + cabinetDOM.HasAdresse("cabinet"));
         Console.WriteLine("Adresse complète de chaque patient : " + cabinetDOM.HasAdresse("patient"));
         Console.WriteLine("Numéro de sécu d'Alécole valide : " + cabinetDOM.IsNumeroValide("Alécole"));
         Console.WriteLine("Tous les numéros de sécu valides : " + cabinetDOM.AreTousNumerosValides());

         // ---------- DOM : ajouts (poly 7.3.3) ----------
         Console.WriteLine("--- DOM : ajouts ---");
         cabinetDOM.AddInfirmier("Némard", "Jean");
         cabinetDOM.AddPatient("Niskotch", "Nicole", "F", "1980-01-01", "280010101001024",
             null, "10", "rue de la Paix", "38000", "Grenoble");
         cabinetDOM.AddVisite("Niskotch", "2015-12-08", "001", "101", "pi", "AMI", "1.5");
         cabinetDOM.Save("./data/xml/cabinet_dom.xml");

         // le fichier modifié par DOM doit toujours respecter le schéma
         Console.WriteLine("--- cabinet_dom.xml ---");
         await XMLUtils.ValidateXmlFileAsync("http://www.univ-grenoble-alpes.fr/l3miage/medical",
             "./data/xsd/cabinet.xsd", "./data/xml/cabinet_dom.xml");
         
         //serialisation
        XMLManager<Cabinet> CabinetSerializer;
        CabinetSerializer = new XMLManager<Cabinet>();

        // ici on fait le chargement de xml 
        Cabinet monCabinet = CabinetSerializer.Load("./data/xml/cabinet.xml");
        
        Console.WriteLine("avant la mise à jour de la mémoire");
        Console.WriteLine(monCabinet);

        // ajout de patient ( ce n'est pas obligatoire pour le focntionnement eux mm mais c'est la consigne du prf )
        Cabinet.Patient nouveauPatient = new Cabinet.Patient {
            _NomP = "Niskotch",
            _PrenomP = "Nicole",
            _Sexe = "F",
            _Naissance = "1980-01-01",
            _AdresseP = new Cabinet.Adresse {
                _Etage = null,
                _Numero = "10",
                _Rue = "rue de la Paix",
                _CodePostal = "38000",
                _Ville = "Grenoble"
            },
            _NumeroP = "280010101001024"
        };
        
        
        monCabinet._Patients.listePatient.Add(nouveauPatient); // on ajoute le pateint dans la liste de la mémoire 

        // on ajoute une visite au patient qui existe déja

        Cabinet.Visite nouvelleVisite = new Cabinet.Visite {
            _Date = "2023-12-08",
            _Intervenant = "001" 
        };

        // ajoute de act

        Cabinet.Acte nouvelActe = new Cabinet.Acte {
            _IdA = "101",
            _Type = "pi",
            _Cle = "AMI",
            _Coef = 1.5f
        }; 

        nouvelleVisite.listeActe.Add(nouvelActe);
        monCabinet._Patients.listePatient[0].listeVisite.Add(nouvelleVisite);


        // mise à jour de mem 
        Console.WriteLine("APRES MODIFICATION (Ajout de Nicole Niskotch) ");
        Console.WriteLine(monCabinet);

        //  et on sauvegarde dans un nouveau fichier 
        CabinetSerializer.Save("./data/xml/cabinet_modif.xml", monCabinet);
        //validation du fichier produit par la serialisaion 
        Console.WriteLine("--- cabinet_modif.xml ---");
        await XMLUtils.ValidateXmlFileAsync("http://www.univ-grenoble-alpes.fr/l3miage/medical" , "./data/xsd/cabinet.xsd" , "./data/xml/cabinet_modif.xml");

        Console.WriteLine("--- Serveur HTTP ---");
        CabinetServer server = new CabinetServer("./data/xml/cabinet.xml");
        await server.Start();
    }
    
}